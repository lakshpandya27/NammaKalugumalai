namespace NammaKalugumalai.Shared;

public class ChunkUploadDto
{
    public string FileId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }
    public int TotalChunks { get; set; }
    public byte[] Data { get; set; } = Array.Empty<byte>();
}

public class UploadResultDto
{
    public string FileId { get; set; } = string.Empty;
    public string MediaUrl { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
}
