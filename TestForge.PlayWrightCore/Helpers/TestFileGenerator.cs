using Microsoft.Playwright;

namespace TestForge.PlayWrightCore.Helpers
{
    public static class TestFileGenerator
    {
        /// <summary>
        /// Creates a 1x1 transparent PNG (167 bytes)
        /// </summary>
        public static FilePayload CreatePng(string fileName = "test.png")
        {
            var pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
            return new FilePayload
            {
                Name = fileName,
                MimeType = "image/png",
                Buffer = Convert.FromBase64String(pngBase64)
            };
        }

        /// <summary>
        /// Creates a 1x1 red JPG (631 bytes)
        /// </summary>
        public static FilePayload CreateJpg(string fileName = "test.jpg")
        {
            var jpgBase64 = "/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAABAAEDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAv/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/8QAFQEBAQAAAAAAAAAAAAAAAAAAAAX/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIRAxEAPwCwAA//2Q==";
            return new FilePayload
            {
                Name = fileName,
                MimeType = "image/jpeg",
                Buffer = Convert.FromBase64String(jpgBase64)
            };
        }

        /// <summary>
        /// Creates a minimal valid PDF with text "Test PDF"
        /// </summary>
        public static FilePayload CreatePdf(string fileName = "test.pdf")
        {
            var pdfContent = @"%PDF-1.4
1 0 obj
<< /Type /Catalog /Pages 2 0 R >>
endobj
2 0 obj
<< /Type /Pages /Kids [3 0 R] /Count 1 >>
endobj
3 0 obj
<< /Type /Page /Parent 2 0 R /Resources << /Font << /F1 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> >> >> /MediaBox [0 0 612 792] /Contents 4 0 R >>
endobj
4 0 obj
<< /Length 44 >>
stream
BT
/F1 12 Tf
100 700 Td
(Test PDF) Tj
ET
endstream
endobj
xref
0 5
0000000000 65535 f 
0000000009 00000 n 
0000000058 00000 n 
0000000115 00000 n 
0000000317 00000 n 
trailer
<< /Size 5 /Root 1 0 R >>
startxref
409
%%EOF";

            return new FilePayload
            {
                Name = fileName,
                MimeType = "application/pdf",
                Buffer = System.Text.Encoding.ASCII.GetBytes(pdfContent)
            };
        }

        /// <summary>
        /// Creates a text file
        /// </summary>
        public static FilePayload CreateText(string fileName = "test.txt", string content = "Test file content")
        {
            return new FilePayload
            {
                Name = fileName,
                MimeType = "text/plain",
                Buffer = System.Text.Encoding.UTF8.GetBytes(content)
            };
        }
    }
}
