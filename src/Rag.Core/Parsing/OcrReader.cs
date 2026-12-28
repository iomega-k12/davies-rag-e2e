using TesseractOCR;
using TesseractOCR.Enums;
using TesseractOCR.Exceptions;
using UglyToad.PdfPig;
using Image = TesseractOCR.Pix.Image;
using Page = UglyToad.PdfPig.Content.Page;

namespace Rag.Core.Parsing;

/// <param name="Confidence">How sure Tesseract is, from 0 to 1. A high value doesn't mean that every word is right.</param>
public sealed record OcrPage(int Page, string Text, double Confidence);

/// <summary>Reads scanned PDFs. A scan has no text, only one or more images on every page.</summary>
/// <param name="languageFolder">The folder with eng.traineddata, which Tesseract needs to recognise English.</param>
public sealed class OcrReader(string languageFolder)
{
    private const string Language = "eng";

    public List<OcrPage> Read(string path)
    {
        using var pdf = PdfDocument.Open(path);
        using var engine = CreateEngine();
        return [.. pdf.GetPages().Select(page => ReadPage(engine, page))];
    }

    private Engine CreateEngine()
    {
        var file = Path.Combine(languageFolder, Language + ".traineddata");
        if (!File.Exists(file))
            throw new RagException($"Tesseract's language file is missing: {file}");

        try
        {
            var engine = new Engine(languageFolder, Language, EngineMode.LstmOnly);
            // Tesseract would otherwise print its own notes between our messages.
            engine.SetVariable("debug_file", OperatingSystem.IsWindows() ? "NUL" : "/dev/null");
            return engine;
        }
        catch (Exception ex) when (ex is TesseractException or DllNotFoundException)
        {
            throw new RagException($"Tesseract can't start: {ex.Message}");
        }
    }

    private static OcrPage ReadPage(Engine engine, Page page)
    {
        var texts = new List<string>();
        var confidences = new List<double>();
        foreach (var image in page.GetImages().OrderByDescending(image => image.BoundingBox.Top))
        {
            // A temporary file, because Tesseract's image library can't read from memory on Windows without a warning.
            var file = Path.GetTempFileName();
            try
            {
                // A scan is usually stored as a JPEG, which can be used as it is. Other formats are converted to PNG.
                File.WriteAllBytes(file, image.TryGetPng(out var png) ? png : image.RawBytes.ToArray());
                using var picture = Image.LoadFromFile(file);
                using var result = engine.Process(picture);
                texts.Add(result.Text.Trim());
                confidences.Add(result.MeanConfidence);
            }
            catch (IOException ex)
            {
                throw new RagException($"The image on page {page.Number} can't be read: {ex.Message}");
            }
            finally
            {
                File.Delete(file);
            }
        }
        return new OcrPage(page.Number, string.Join("\n\n", texts), confidences.DefaultIfEmpty(0).Average());
    }
}
