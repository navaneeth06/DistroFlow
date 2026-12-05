using System.Text;
using DistroFlow.Application.Common;

namespace DistroFlow.UnitTests.Common;

public class ImageFilesTests
{
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];

    [Fact]
    public void Detects_jpeg_png_and_webp_from_their_first_bytes()
    {
        Assert.Equal(".jpg", ImageFiles.DetectExtension([0xFF, 0xD8, 0xFF, 0xE0, 0x00]));
        Assert.Equal(".png", ImageFiles.DetectExtension(Png));
        Assert.Equal(".webp", ImageFiles.DetectExtension(Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBPVP8 ")));
    }

    [Theory]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>")]
    [InlineData("MZ executable pretending to be an image")]
    [InlineData("GIF89a")]
    [InlineData("RIFF\0\0\0\0WAVEfmt ")]
    [InlineData("")]
    public void Rejects_anything_else(string content)
    {
        Assert.Null(ImageFiles.DetectExtension(Encoding.ASCII.GetBytes(content)));
    }
}
