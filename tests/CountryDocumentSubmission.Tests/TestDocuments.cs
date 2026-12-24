using System.Net.Http.Headers;
using System.Text;

namespace CountryDocumentSubmission.Tests;

public static class TestDocuments
{
    public static byte[] Pdf(string marker) => Encoding.ASCII.GetBytes(
        $"%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n{marker}\n");

    public static byte[] Docx(string marker) => Encoding.UTF8.GetBytes($"PK\u0003\u0004DOCX-{marker}");

    public static MultipartFormDataContent PdfUpload(string fileName, string marker)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Pdf(marker));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(file, "file", fileName);
        return content;
    }

    public static MultipartFormDataContent TextUpload()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("not a document"));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "file", "notes.txt");
        return content;
    }
}
