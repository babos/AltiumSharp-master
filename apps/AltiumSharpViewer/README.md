# AltiumSharp Viewer

Windows Forms application per visualizzare e ispezionare file Altium Designer.

## Funzionalità

- Apertura file Altium (.PcbLib, .SchLib, .PcbDoc, .SchDoc)
- Visualizzazione struttura ad albero del contenuto
- Ispezione dettagli componenti e primitive
- Interfaccia user-friendly con menu e split view

## Tipi di file supportati

- **PcbLib**: Librerie PCB footprint
- **SchLib**: Librerie simboli schematici
- **PcbDoc**: Documenti PCB (board)
- **SchDoc**: Documenti schematici

## Requisiti

- Windows (WinForms richiede Windows)
- .NET 10.0 Runtime

## Compilazione

Su Windows:
```bash
dotnet build apps/AltiumSharpViewer/AltiumSharpViewer.csproj
dotnet run --project apps/AltiumSharpViewer/AltiumSharpViewer.csproj
```

Su macOS (solo per development, non eseguibile):
```bash
dotnet build apps/AltiumSharpViewer/AltiumSharpViewer.csproj
# L'esecuzione richiede Windows
```

## Utilizzo

1. Avvia l'applicazione
2. File → Open (Ctrl+O)
3. Seleziona un file Altium (.PcbLib, .SchLib, .PcbDoc, .SchDoc)
4. Naviga la struttura nell'albero
5. Seleziona un elemento per vedere i dettagli

## Architettura

L'applicazione utilizza:
- `OriginalCircuit.Altium` per leggere file Altium
- `OriginalCircuit.Altium.Rendering.Core` per rendering capabilities
- `OriginalCircuit.Altium.Rendering.Raster` per export PNG/JPG

## Future Features

- [ ] Rendering visuale di schematici e PCB
- [ ] Export to PNG/SVG
- [ ] Search functionality
- [ ] Properties grid view
- [ ] Component comparison
- [ ] BOM extraction UI
