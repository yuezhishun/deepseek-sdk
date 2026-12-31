using System.Text.Json.Serialization;

namespace DeepSeek.Search;

public sealed class ImageSearchRequest
{
    public string Type => Image is null ? "text_to_image" : "image_to_image";

    /// <summary>以文搜图时必填，以图搜图时可作为辅助检索文本。</summary>
    public string? Query { get; set; }

    /// <summary>以图搜图时使用的查询图片。</summary>
    public ImageSearchInput? Image { get; set; }

    public int? Count { get; set; }

    [JsonPropertyName("ori_question")]
    public string? OriginalQuestion { get; set; }

    public string? Localization { get; set; }
    public bool NeedContent { get; set; }
}

public sealed class ImageSearchInput
{
    /// <summary>查询图片的 HTTP(S) 地址，与 <see cref="Data"/> 二选一。</summary>
    public string? Url { get; set; }

    /// <summary>查询图片的原始字节，发送时自动编码为 Base64。</summary>
    [JsonPropertyName("base64")]
    public byte[]? Data { get; set; }

    public ImageSearchRegion? Region { get; set; }
}

/// <summary>参与搜索的图片区域，坐标相对于图片宽高，取值范围为 0 到 1。</summary>
public sealed class ImageSearchRegion
{
    public double XMin { get; set; }
    public double YMin { get; set; }
    public double XMax { get; set; } = 1;
    public double YMax { get; set; } = 1;
}

public sealed class ImageSearchResult
{
    public ImageSearchMatch Image { get; set; } = new();
    public double RerankScore { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public IList<ImageSearchContentPart> Content { get; set; } = [];
    public string? SiteName { get; set; }
    public string? SiteIcon { get; set; }
    public DateTimeOffset? Date { get; set; }
    public int Authority { get; set; }
}

public sealed class ImageSearchMatch
{
    [JsonPropertyName("originurl")]
    public string? OriginalUrl { get; set; }

    public string ImageAlt { get; set; } = string.Empty;

    /// <summary>DeepSeek 提供的临时图片链接，有效期为 7 天。</summary>
    public string? Url { get; set; }

    /// <summary>DeepSeek 提供的临时缩略图链接，有效期为 7 天。</summary>
    public string? ThumbnailUrl { get; set; }
}

public sealed class ImageSearchContentPart
{
    /// <summary>图文分段的类型，官方定义为 text 或 image。</summary>
    public string Type { get; set; } = string.Empty;

    public string? Text { get; set; }

    [JsonPropertyName("img_url")]
    public string? ImageUrl { get; set; }

    [JsonPropertyName("img_alt")]
    public string? ImageAlt { get; set; }
}
