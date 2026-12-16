using TekniTek.Api.Common.Storage;
using Xunit;

namespace TekniTek.Api.Tests;

/// <summary>Validación de imágenes compartida por fotos de solicitud y avatares.</summary>
public sealed class ImageUploadValidatorTests
{
    [Theory]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/png", ".png")]
    [InlineData("image/webp", ".webp")]
    public async Task AcceptsSupportedFormatsWithMatchingSignature(string contentType, string extension)
    {
        var bytes = extension switch
        {
            ".jpg" => TestSupport.Jpeg(),
            ".png" => TestSupport.Png(),
            _ => TestSupport.WebP()
        };

        var result = await ImageUploadValidator.ValidateAsync(
            TestSupport.FormFile(bytes, contentType), CancellationToken.None);

        Assert.Null(result.Error);
        Assert.Equal(extension, result.Extension);
    }

    [Fact]
    public async Task RejectsEmptyOrOversizedFilesAndUnsupportedTypes()
    {
        var empty = await ImageUploadValidator.ValidateAsync(
            TestSupport.FormFile([], "image/png"), CancellationToken.None);
        var tooLarge = await ImageUploadValidator.ValidateAsync(
            TestSupport.FormFile(new byte[ImageUploadValidator.MaximumImageBytes + 1], "image/png"), CancellationToken.None);
        var pdf = await ImageUploadValidator.ValidateAsync(
            TestSupport.FormFile("%PDF-1.7"u8.ToArray(), "application/pdf"), CancellationToken.None);
        var nullFile = await ImageUploadValidator.ValidateAsync(null, CancellationToken.None);

        Assert.NotNull(empty.Error);
        Assert.NotNull(tooLarge.Error);
        Assert.NotNull(pdf.Error);
        Assert.NotNull(nullFile.Error);
    }

    [Fact]
    public async Task RejectsContentThatDoesNotMatchDeclaredFormat()
    {
        var result = await ImageUploadValidator.ValidateAsync(
            TestSupport.FormFile(TestSupport.WebP(), "image/png"), CancellationToken.None);

        Assert.Null(result.Extension);
        Assert.Contains("does not match", result.Error);
    }
}
