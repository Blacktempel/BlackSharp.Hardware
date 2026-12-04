# BlackSharp.Tools.JEDECManufacturerGenerator

Generates the committed C# JEDEC JEP106 manufacturer mapping from an official
JEDEC PDF. PDF files must not be committed.

## Update workflow

1. Place the new official JEDEC PDF in `Input`. The PDF file name is arbitrary.
2. Build `BlackSharp.Hardware.Memory` or the complete solution.
3. Verify and commit
   `BlackSharp.Hardware.Memory/Generated/JEP106ManufacturerMapping.g.cs`.
4. Remove the PDF again.

If `Input` contains no PDF, the generator is not built or executed and the
committed mapping remains unchanged. If multiple PDFs are present, the
lexically newest file name is used.

When a PDF is present, MSBuild checks the timestamps of the inputs and outputs
before building and running the generator. If the generator runs, hashes of the
PDF, generator binary and existing generated source can skip unchanged inputs.
Changed PDFs are parsed and rendered to canonical C# first. The committed file
is rewritten only when the resulting bytes differ.

## Manual generation

Run from the repository root:

```powershell
dotnet run --project Tools\BlackSharp.Tools.JEDECManufacturerGenerator -- `
  --input-directory Tools\BlackSharp.Tools.JEDECManufacturerGenerator\Input `
  --output BlackSharp.Hardware.Memory\Generated\JEP106ManufacturerMapping.g.cs `
  --stamp BlackSharp.Hardware.Memory\obj\JEP106ManufacturerMapping.stamp
```

The generated source is deterministic and contains the extracted document ID,
revision and manufacturer mapping. It deliberately contains no PDF file name or
PDF hash. If `--stamp` is supplied, unchanged inputs can be skipped before PDF
text extraction.

## Diagnostics

Use `--dump-text <file>` to inspect the text extracted from the PDF when JEDEC
changes the layout and the parser needs to be adjusted.

## Dependency

PDF text extraction uses [`PdfPig`](https://github.com/UglyToad/PdfPig), which is Apache-2.0 licensed.
