namespace Model;

public static class ProfileImage
{
    public const int MaxBytes = 1024 * 1024;
    public const int MaxSide = 300;

    public static bool HasJpegMarkers(byte[] image) =>
        image is [0xff, 0xd8, 0xff, .., 0xff, 0xd9];

    public static string DataUrl(byte[] image) =>
        "data:image/jpeg;base64," + Convert.ToBase64String(image);
}
