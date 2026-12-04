# BE2-14: Medicine-pack OCR

`POST /api/ocr/pack` (multipart, field `image`, bearer token) reads a photo of a medicine pack and suggests the medicine, strength and expiry date, to pre-fill the listing form (FE1-10). The photo is read and forgotten; nothing is stored.

## How it works
1. `TesseractTextReader` (Shefaa.API, behind `IImageTextReader`) reads the text from the image. This is the only part that is OCR; no model is built or trained by us.
2. `PackTextParser` (plain code) compares the text with the catalog from BE2-01:
   - a brand name found in the text gives `medicineId` and `matchedBy: "BrandName"`;
   - otherwise the medicines whose active ingredients all appear are candidates (`matchedBy: "Ingredient"`);
   - the strengths read from the pack (for example `500 mg`) rank the candidates;
   - `medicineId` is set only when one medicine wins clearly. Otherwise the donor picks from `candidates` (at most 5).
3. Strengths: a number and a unit (mg, mcg, g, ml, IU, %) in one format. Expiry: the date after an EXP / "use before" label (formats such as 12/2027, 2027-12, Dec 2027, 31/12/2027; month-only dates mean the last day of the month), otherwise the latest date on the pack.

## Response
`{ medicineId, medicineName, matchedBy, strengths[], expiryDate, candidates[{id, brandName}], confidence, rawText }`.
`confidence` (0 to 100) is how sure the engine is about the characters it read, not whether the picture is a medicine pack. Use `medicineId` and `candidates` to decide. Every value is a suggestion for the donor to confirm.

## Setup (each machine)
- NuGet package `Tesseract` in `Shefaa.API.csproj`.
- Language data `eng.traineddata` in `%LOCALAPPDATA%\Shefaa\tessdata` (or the folder in config key `Ocr:TessdataPath`). Download it from the tessdata_fast repository of the Tesseract project; it is about 4 MB and is not in Git.
- For Azure (BE1-17): the language file and Tesseract's native libraries must be deployed with the app; check this before the demo.

## Tested
Four generated images (clean text): brand name found with strength and expiry, ingredient-only gives several candidates and no pick, unrelated text gives nothing, a non-image is rejected with 400. Real photos of boxes (curved, glossy, mixed languages) are expected to read worse; run the demo box through it before the presentation. Arabic text is not supported (English language data only).

## Limits and ideas
- Tesseract is free but less accurate than a cloud OCR on real photos. `IImageTextReader` lets us switch to Azure AI Vision or Google Vision by writing one class and changing one registration line.
- The parser is plain code and needs unit tests (BE2-15).