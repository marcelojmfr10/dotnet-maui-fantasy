using Android.Graphics;
using Android.Media;
using Fantasy.Mobile.Core.Services;
using Path = System.IO.Path;

namespace Fantasy.Mobile.Services;

public sealed class PhotoPicker(IMediaPicker mediaPicker) : IPhotoPicker
{
    private const int MaxSide = 800;
    private const int JpegQuality = 85;

    public async Task<byte[]?> PickAsync()
    {
        var photo = await mediaPicker.PickPhotoAsync();
        if (photo is null)
        {
            return null;
        }

        // A disco y no a memoria: la foto original puede pesar decenas de MB.
        var path = Path.Combine(FileSystem.CacheDirectory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var source = await photo.OpenReadAsync())
            await using (var target = File.Create(path))
            {
                await source.CopyToAsync(target);
            }

            return await Task.Run(() => ToSmallJpeg(path));
        }
        catch (Exception exception) when (exception is IOException or Java.Lang.Throwable)
        {
            throw new InvalidPhotoException(exception);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static byte[] ToSmallJpeg(string path)
    {
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(path, bounds);
        var longest = Math.Max(bounds.OutWidth, bounds.OutHeight);
        if (longest <= 0)
        {
            throw new InvalidPhotoException();
        }

        // InSampleSize reduce al decodificar (potencias de 2) y evita cargar la foto completa.
        var sample = 1;
        while (longest / (sample * 2) >= MaxSide)
        {
            sample *= 2;
        }

        using var decoded = BitmapFactory.DecodeFile(path, new BitmapFactory.Options { InSampleSize = sample })
            ?? throw new InvalidPhotoException();

        using var matrix = new Matrix();
        var scale = Math.Min(1f, (float)MaxSide / Math.Max(decoded.Width, decoded.Height));
        matrix.PostScale(scale, scale);
        matrix.PostRotate(ReadRotation(path));
        using var result = Bitmap.CreateBitmap(decoded, 0, 0, decoded.Width, decoded.Height, matrix, true);

        // JPG no tiene transparencia: sin fondo, lo transparente saldría negro.
        using var opaque = Bitmap.CreateBitmap(result.Width, result.Height, Bitmap.Config.Argb8888!);
        using (var canvas = new Canvas(opaque))
        {
            canvas.DrawColor(Android.Graphics.Color.White);
            canvas.DrawBitmap(result, 0, 0, null);
        }

        using var output = new MemoryStream();
        opaque.Compress(Bitmap.CompressFormat.Jpeg!, JpegQuality, output);
        return output.ToArray();
    }

    // La cámara guarda el giro en los metadatos, que se pierden al volver a comprimir.
    private static float ReadRotation(string path)
    {
        using var exif = new ExifInterface(path);
        return (Orientation)exif.GetAttributeInt(ExifInterface.TagOrientation, (int)Orientation.Normal) switch
        {
            Orientation.Rotate90 => 90,
            Orientation.Rotate180 => 180,
            Orientation.Rotate270 => 270,
            _ => 0
        };
    }
}
