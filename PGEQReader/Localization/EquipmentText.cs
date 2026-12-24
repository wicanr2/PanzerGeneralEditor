using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace PGEQReader
{
    // C# 5, shared by the Framework reader and the linked Avalonia build.
    // Selecting display text never changes the code page of a unit name.
    public sealed class EquipmentText
    {
        private static readonly XElement[] Rows = Load();
        private readonly Dictionary<string, string> values;
        public string Language { get; private set; }
        public IEnumerable<string> Keys { get { return values.Keys; } }

        private static XElement[] Load()
        {
            using (var input = typeof(EquipmentText).Assembly.GetManifestResourceStream("PGEQReader.Strings.xml"))
            {
                if (input == null) throw new InvalidOperationException("Missing PGEQReader.Strings.xml");
                return XDocument.Load(input).Elements("strings").Elements("s").ToArray();
            }
        }

        private static string Required(XElement row, string name)
        {
            var attribute = row.Attribute(name);
            if (attribute == null) throw new FormatException(name);
            return attribute.Value;
        }

        public EquipmentText(string language)
        {
            Language = language == "ja" || language == "zh-CN" || language == "it" || language == "zh-TW" ? language : "en";
            values = Rows.ToDictionary(r => Required(r, "key"), r =>
                r.Attribute(Language) == null ? Required(r, "en") : Required(r, Language));
        }

        public string this[string key]
        {
            get
            {
                return values.ContainsKey(key) ? values[key] : "[" + key + "]";
            }
        }

        public string TypeName(int type)
        {
            return this[type >= 0 && type <= 17 ? "Type" + type.ToString(CultureInfo.InvariantCulture) : "Unknown"];
        }

        public string MoveName(int move)
        {
            return this[move >= 0 && move <= 7 ? "Move" + move.ToString(CultureInfo.InvariantCulture) : "Unknown"];
        }
    }
}
