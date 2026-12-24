# Panzer General Editor

[English](README.md) · [繁體中文](README.zh-TW.md) · **Italiano** · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

Con PGEdit puoi modificare i nomi delle unità, i valori di attacco e difesa, il movimento, le scorte e il costo di acquisto nei file `PANZEQUP.EQP` di **Panzer General** e **Allied General**.

La versione attuale usa Avalonia e .NET 8 su Windows, Linux e macOS. Il progetto originale per Windows Forms è disponibile nella cartella [PGEdit](PGEdit/).

![Interfaccia italiana con il caccia ME262A1 e il grafico delle caratteristiche](images/avalonia-it.png)

[Interfaccia inglese](images/avalonia-en.png) · [Interfaccia in cinese tradizionale](images/avalonia-zh-TW.png)

[Cinese semplificato](images/avalonia-zh-CN.png) · [Giapponese](images/avalonia-ja.png)

## Primi passi

1. Crea una copia del file `PANZEQUP.EQP` della tua edizione. Per una prova puoi anche copiare il [file di esempio](PGEQConsole/PANZEQUP.EQP).
2. Seleziona **Italiano** nella barra in alto. L’editor ricorda la lingua scelta. Puoi cambiarla senza perdere la selezione, la ricerca o le modifiche in corso.
3. Scegli la codifica dei nomi sotto l’elenco delle unità e apri la copia con **Ctrl+O**. Se gli accenti appaiono errati, cambia codifica e riapri il file.
4. Cerca un’unità per nome o classe, modifica i valori e premi **Ctrl+S** per verificare le differenze. Conferma il salvataggio prima di passare a un’altra unità.

Al primo salvataggio dopo l’apertura, l’editor crea nella stessa cartella una copia `.bak` con data e ora. **Ctrl+Z** annulla una modifica salvata e **Ctrl+Y** la ripristina. Entrambi i comandi scrivono direttamente sul file aperto. La cronologia conserva fino a 100 modifiche.

## Modifica in tabella

Apri una copia del file e premi **Ctrl+G**. Fai doppio clic su una cella per modificarla oppure copia da Excel un intervallo rettangolare senza intestazioni, seleziona la cella iniziale e premi **Ctrl+V**. Le righe seguono l’ordine del file. Il numero dell’unità è di sola lettura. Inserisci valori da 0 a 255 e prezzi da 0 a 3060 in multipli di 12. Premi **Ctrl+S**, verifica le modifiche e conferma il salvataggio. Nella finestra principale **Ctrl+Z** annulla l’intero gruppo e **Ctrl+Y** lo ripristina.

![Modifica in tabella](images/table-it.png)

### Modifica con Excel (.xlsx)

1. Apri una copia del file EQP, premi **Ctrl+G** e scegli **Esporta Excel**. La cartella di lavoro include anche le modifiche in sospeso.
2. Modifica i nomi e i valori nel foglio **Equipment**. Mantieni tutte le unità, le intestazioni e gli ID. Se ordini i dati, sposta le righe intere, ID compresi. Incolla i risultati delle formule come valori, salva in formato `.xlsx` e chiudi il file.
3. Torna allo stesso file EQP invariato con la stessa codifica. Salva o scarta le modifiche in sospeso prima di scegliere **Importa Excel**. Se hai salvato modifiche al file EQP, esportalo di nuovo.
4. Controlla il numero di unità e celle modificate e confronta i valori. Scegli **Applica alla tabella** oppure annulla senza modificare i dati. L’importazione aggiorna solo la tabella. Premi **Ctrl+S** per controllare e confermare. Nella finestra principale **Ctrl+Z** annulla l’intero gruppo.

Ordina insieme le colonne **A–S** e conserva il codice in S. Nei file v1.3.0 mantieni l’ordine originale degli ID. I nomi cancellati e gli ID scambiati da soli bloccano l’importazione. Controlla gli indirizzi delle celle segnalate e gli avvisi di ordinamento.

PGEdit verifica l’impronta del file, la codifica e gli ID. Conserva il foglio nascosto **PGEdit**. Sono supportate solo le cartelle esportate dall’editor, senza macro. Non occorre installare Excel per usare PGEdit.

## Compatibilità dei file

L’editor controlla la struttura del file. **La versione del gioco e la codifica dei nomi non vengono rilevate automaticamente.** La lingua dell’interfaccia è indipendente dalla codifica.

| Edizione | Verifiche effettuate |
| --- | --- |
| Panzer General per DOS 1.2 | Un file da dischetto e uno da CD-ROM. Per tutte le 424 unità di ciascun file sono state verificate la lettura, la modifica, la riapertura e il ripristino byte per byte. |
| Panzer General per Windows 95 | I tre file di esempio del progetto hanno superato le prove di lettura e scrittura. La versione di origine resta da confermare. |
| Allied General per Windows | La dimensione documentata per la versione 1.1 coincide con quella degli esempi. La sola dimensione non identifica il gioco. |

I due file DOS contengono 21.252 byte ciascuno e differiscono in otto byte, tra cui il valore di attacco contro bersagli leggeri del **GB Archer**. L’esempio del progetto contiene 13 record in più. Usa una copia del file della tua edizione.

I nomi nei due file DOS contengono solo caratteri ASCII. La prova con il nome **Città** inserito in CP850 verifica la gestione dell’accento. La codifica di un’edizione italiana originale resta da confermare. Il caricamento dei file modificati nei giochi originali non è stato verificato.

- I primi due byte indicano il numero di record in formato little-endian. L’editor accetta da 2 a 500 record di 50 byte, compreso il primo record `RESERVED`, e controlla la lunghezza esatta del file.
- Sono disponibili Big5 (CP950, predefinita), DOS CP437, DOS CP850 e Windows-1252. GBK e CP932 non sono supportati. Un nuovo nome può occupare fino a 19 byte più il terminatore nullo. Se il nome rimane invariato, l’editor conserva tutti i 20 byte originali.
- Il costo di acquisto è espresso in multipli di 12. I valori intermedi vengono arrotondati al multiplo superiore.

## Compilazione e test

Installa l’SDK .NET 8 ed esegui questi comandi dalla cartella principale del progetto.

```sh
dotnet build PGEdit.Avalonia -c Release
dotnet run --project PGEdit.Avalonia -c Release
```

GitHub Actions esegue entrambe le suite a ogni push e pull request. La prima verifica i file di esempio e l’interfaccia nelle cinque lingue. La seconda genera due file sintetici con la struttura DOS. I test lavorano su copie temporanee.

```sh
dotnet run --project tests/Issue1 -c Release
dotnet run --project tests/Dos -c Release
```

Per ripetere le prove sui [due file di riferimento DOS 1.2](tests/Dos/README.md), indica prima il percorso del file da dischetto e poi quello da CD-ROM. La suite verifica le impronte SHA-256 prima delle prove.

```sh
dotnet run --project tests/Dos -c Release -- /path/to/floppy/PANZEQUP.EQP /path/to/cd/DAT/PANZEQUP.EQP
```

Per creare un eseguibile autonomo per Windows x64, usa il comando seguente. Per altre piattaforme consulta la [guida ad Avalonia](PGEdit.Avalonia/README.md).

```sh
dotnet publish PGEdit.Avalonia -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./out/win-x64
```
