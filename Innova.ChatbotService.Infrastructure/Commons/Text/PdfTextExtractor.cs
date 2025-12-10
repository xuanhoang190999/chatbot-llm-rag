using System.Text;
using UglyToad.PdfPig;

namespace Innova.ChatbotService.Infrastructure.Commons.Text;

public static class PdfTextExtractor
{
    public static string Extract(string filePath)
    {
        var sb = new StringBuilder();
        using var doc = PdfDocument.Open(filePath);
        foreach (var page in doc.GetPages())
            sb.AppendLine(page.Text);
        return sb.ToString();
    }
}