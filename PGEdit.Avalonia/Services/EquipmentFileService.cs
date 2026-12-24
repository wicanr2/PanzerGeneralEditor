using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PGEdit.Avalonia.Models;
using PGEQReader;

namespace PGEdit.Avalonia.Services;

// UI language is independent from the codec selected at open time.
public sealed class EquipmentFileService
{
    private pgeq_reader _reader = new();
    private Encoding _codec = Encoding.ASCII;
    private byte[] _image = Array.Empty<byte>();
    private byte[] _original = Array.Empty<byte>();
    public string? FilePath { get; private set; }
    public bool IsLoaded => FilePath != null;
    public int CodePage => _codec.CodePage;
    public string SourceHash => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(_image));
    private static int Offset(int i) => pgeq_reader.FirstUnit + i * pgeq_reader.RecordSize;

    public IReadOnlyList<UnitDto> Open(string path, int codePage = 950)
    {
        if (codePage is not (950 or 437 or 850 or 1252))
            throw new ArgumentOutOfRangeException(nameof(codePage));
        using var file = File.OpenRead(path);
        if (file.Length > 2 + pgeq_reader.MaxRecords * pgeq_reader.RecordSize)
            throw new InvalidDataException();
        var image = new byte[(int)file.Length];
        file.ReadExactly(image);
        var reader = pgeq_reader.FromImage(image);
        var codec = Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback,
                                          DecoderFallback.ExceptionFallback);
        // Check every name before replacing a previously loaded document.
        for (int i = 0; i < reader.get_count(); i++)
            Decode(image, i, codec);
        _reader = reader;
        _image = image;
        _original = (byte[])image.Clone();
        _codec = codec;
        FilePath = path;
        return ReadAll();
    }

    private static string Decode(byte[] bytes, int index, Encoding codec)
    {
        var name = bytes.AsSpan(Offset(index), 20);
        int end = name.IndexOf((byte)0);
        return codec.GetString(end < 0 ? name : name[..end]);
    }

    private byte[] NameBytes(UnitDto unit)
    {
        int i = unit.Index;
        if ((uint)i >= _reader.get_count()) throw new ArgumentOutOfRangeException(nameof(unit));
        // Preserve full-width labels, DBCS aliases and bytes following a NUL, including on Undo.
        if (unit.Name == Decode(_image, i, _codec)) return _image.AsSpan(Offset(i), 20).ToArray();
        if (unit.Name == Decode(_original, i, _codec)) return _original.AsSpan(Offset(i), 20).ToArray();
        if (unit.Name.Contains('\0') || _codec.GetByteCount(unit.Name) > 19)
            throw new EncoderFallbackException();
        var result = new byte[20];
        int length = _codec.GetBytes(unit.Name, result);
        if (_codec.GetString(result, 0, length) != unit.Name) throw new EncoderFallbackException();
        return result;
    }

    public void ValidateName(UnitDto unit) => _ = NameBytes(unit);

    public IReadOnlyList<UnitDto> ReadAll()
    {
        var n = _reader.get_count();
        var list = new List<UnitDto>(n);
        for (var i = 0; i < n; i++)
            list.Add(ReadOne(i));
        return list;
    }

    public UnitDto ReadOne(int i)
    {
        if ((uint)i >= _reader.get_count()) throw new ArgumentOutOfRangeException(nameof(i));
        int s = 0, h = 0, a = 0, n = 0;
        int gd = 0, ad = 0, cd = 0;
        int fuel = 0, ammo = 0;

        _reader.get_attack(i, ref s, ref h, ref a, ref n);
        _reader.get_defense(i, ref gd, ref ad, ref cd);
        _reader.get_fuel_ammo(i, ref fuel, ref ammo);

        return new UnitDto
        {
            Index = i,
            Name = Decode(_image, i, _codec),
            Type = (UnitType)_reader.get_type(i),
            MoveType = (MoveType)_reader.get_move_type(i),
            SoftAttack = s,
            HardAttack = h,
            AirAttack = a,
            NavalAttack = n,
            GroundDefense = gd,
            AirDefense = ad,
            CloseDefense = cd,
            Initiative = _reader.get_initiative(i),
            Range = _reader.get_range(i),
            Spotting = _reader.get_spotting(i),
            Movement = _reader.get_movement(i),
            Fuel = fuel,
            Ammunition = ammo,
            Cost = _reader.get_cost(i),
            LevelPression = _reader.get_level_pression(i),
            InitForce = _reader.get_init_force(i),
            IsGroundUnit = _reader.get_ground_unit(i) == 0,
            Unknown1 = _reader.get_unknown1(i),
            Unknown4 = _reader.get_unknown4(i),
            Unknown5 = _reader.get_unknown5(i),
            LittleIcon = _reader.get_little_icon(i),
        };
    }

    private byte[] Encode(UnitDto u, pgeq_reader pending)
    {
        if (FilePath is null) throw new InvalidOperationException(Ui.Text["NoFile"]);
        var name = NameBytes(u);

        pending.set_attack(u.Index, u.SoftAttack, u.HardAttack, u.AirAttack, u.NavalAttack);
        pending.set_defense(u.Index, u.GroundDefense, u.AirDefense, u.CloseDefense);
        pending.set_initiative(u.Index, u.Initiative);
        pending.set_range(u.Index, u.Range);
        pending.set_spotting(u.Index, u.Spotting);
        pending.set_movement(u.Index, u.Movement);
        pending.set_fuel_ammo(u.Index, u.Fuel, u.Ammunition);
        pending.set_cost(u.Index, u.Cost);
        pending.set_level_pression(u.Index, u.LevelPression);
        pending.set_init_force(u.Index, u.InitForce);

        var record = pending.RecordBytes(u.Index);
        name.CopyTo(record, 0);
        return record;
    }

    public void WriteBack(UnitDto unit) => WriteBatch(new[] { unit });

    public void WriteBatch(IReadOnlyList<UnitDto> units)
    {
        if (FilePath is null) throw new InvalidOperationException(Ui.Text["NoFile"]);
        var pending = pgeq_reader.FromImage(_image);
        var next = (byte[])_image.Clone();
        var seen = new HashSet<int>();
        foreach (var u in units)
        {
            if (!seen.Add(u.Index)) throw new InvalidDataException();
            Encode(u, pending).CopyTo(next, Offset(u.Index));
        }
        var reader = pgeq_reader.FromImage(next);
        using var file = File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        if (file.Length != _image.Length) throw new IOException();
        var actual = new byte[_image.Length];
        file.ReadExactly(actual);
        if (!_image.AsSpan().SequenceEqual(actual)) throw new IOException();
        if (_image.AsSpan().SequenceEqual(next)) return;

        // Validate the entire batch before writing. Keep the exclusive handle for rollback.
        int start = units.Count == 1 ? Offset(units[0].Index) : 0;
        int length = units.Count == 1 ? pgeq_reader.RecordSize : next.Length;
        void Write(byte[] data)
        {
            file.Position = start;
            file.Write(data, start, length);
            file.Flush(true);
        }
        try { Write(next); }
        catch (IOException) { Write(actual); throw; }
        _image = next;
        _reader = reader;
    }
}
