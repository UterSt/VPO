using System.IO.Compression;
using System.Text;
using Wordition.Application.UseCases;
using Wordition.Application.UseCases.Texts.Factory;

namespace Wordition.Tests.Unit;

// These are ordinary executable acceptance tests, not skipped or inverted assertions.
[Trait("Category", "Unit")]
[Trait("KnownDefect", "true")]
public class KnownTokenizerDefects
{
    [Theory]
    [InlineData("I")]
    [InlineData("a")]
    [InlineData("Hello: (world);")]
    [InlineData("I am a student: (hello); can't!")]
    [Trait("Issue", "DEF-02")]
    public void Tokenizer_AnySupportedReadingText_MustNotLoseCharacters(string text)
    {
        // Arrange / Act
        var tokens = TextTokenizer.Tokenize(text);
        // Assert (expected to fail until DEF-02 is fixed)
        Assert.Equal(text, string.Concat(tokens.Select(x => x.Content)));
    }

    [Fact]
    [Trait("Issue", "DEF-01")]
    public async Task DocxReader_ValidDocument_ExtractsParagraphText()
    {
        // Arrange
        using var stream = CreateDocx("Hello world!");
        var reader = new DocxReaderStrategy();
        // Act
        var text = await reader.ReadFile(stream, default);
        // Assert
        Assert.Contains("Hello world!", text);
    }

    private static MemoryStream CreateDocx(string text)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            Write("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
            Write("_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
            Write("word/document.xml", $"<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>{text}</w:t></w:r></w:p></w:body></w:document>");
            void Write(string path, string content)
            {
                using var writer = new StreamWriter(archive.CreateEntry(path).Open(), Encoding.UTF8);
                writer.Write(content);
            }
        }
        stream.Position = 0;
        return stream;
    }
}
