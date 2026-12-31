using System.ClientModel;
using System.ClientModel.Primitives;
using DeepSeek.Anthropic;
using DeepSeek.Billing;
using DeepSeek.Chat;
using DeepSeek.Completions;
using DeepSeek.Files;
using DeepSeek.Models;
using DeepSeek.Responses;
using DeepSeek.Search;
using System.Text.Json;

namespace DeepSeek;

public partial class DeepSeekClient
{
    private readonly DeepSeekClientOptions _options;
    private readonly ApiKeyCredential? _credential;

    public DeepSeekClient(string apiKey)
        : this(new ApiKeyCredential(apiKey), new DeepSeekClientOptions())
    {
    }

    public DeepSeekClient(string apiKey, DeepSeekClientOptions options)
        : this(new ApiKeyCredential(apiKey), options)
    {
    }

    public DeepSeekClient(ApiKeyCredential credential)
        : this(credential, new DeepSeekClientOptions())
    {
    }

    public DeepSeekClient(ApiKeyCredential credential, DeepSeekClientOptions options)
        : this(DeepSeekClientUtilities.CreateAuthenticationPolicy(credential), options)
    {
        _credential = credential;
    }

    public DeepSeekClient(AuthenticationPolicy authenticationPolicy)
        : this(authenticationPolicy, new DeepSeekClientOptions())
    {
    }

    public DeepSeekClient(AuthenticationPolicy authenticationPolicy, DeepSeekClientOptions options)
    {
        ArgumentGuard.ThrowIfNull(authenticationPolicy, nameof(authenticationPolicy));
        ArgumentGuard.ThrowIfNull(options, nameof(options));

        _options = options.CloneAndFreeze();
        Pipeline = DeepSeekClientUtilities.CreatePipeline(_options, authenticationPolicy);
        Endpoint = _options.Endpoint;
    }

    protected internal DeepSeekClient(ClientPipeline pipeline, Uri endpoint, DeepSeekClientOptions options)
    {
        Pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        Endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public ClientPipeline Pipeline { get; }

    public Uri Endpoint { get; }

    public DeepSeekClientOptions Options => _options;

    public ChatClient GetChatClient(string model) => new(Pipeline, model, Endpoint, _options);

    public ResponsesClient GetResponsesClient(string model) => new(Pipeline, model, Endpoint, _options);

    public FilesClient GetFilesClient() => new(Pipeline, Endpoint, _options);

    /// <summary>通过 Anthropic Files 协议操作同一账号的上传文件。</summary>
    public FilesClient GetAnthropicFilesClient() => new(Pipeline, Endpoint, _options, anthropic: true);

    /// <summary>使用独立 Search API 搜索网页。</summary>
    public ClientResult<IReadOnlyList<SearchResult>> Search(SearchRequest request, RequestOptions? options = null)
    {
        ValidateSearch(request);
        var uri = DeepSeekClientUtilities.CombinePath(Endpoint, "/v1/tools/search");
        using var message = DeepSeekProtocol.CreateRequest(Pipeline, uri, "POST", request,
            DeepSeekProtocol.GetBufferedRequestOptions(options, nameof(Search)));
        return ReadSearchResult<SearchResult>(DeepSeekProtocol.Send(Pipeline, message, uri));
    }

    /// <summary>异步调用独立 Search API。</summary>
    public async Task<ClientResult<IReadOnlyList<SearchResult>>> SearchAsync(SearchRequest request, RequestOptions? options = null)
    {
        ValidateSearch(request);
        var uri = DeepSeekClientUtilities.CombinePath(Endpoint, "/v1/tools/search");
        using var message = DeepSeekProtocol.CreateRequest(Pipeline, uri, "POST", request,
            DeepSeekProtocol.GetBufferedRequestOptions(options, nameof(SearchAsync)));
        return ReadSearchResult<SearchResult>(await DeepSeekProtocol.SendAsync(Pipeline, message, uri).ConfigureAwait(false));
    }

    /// <summary>使用独立 Search API 以文搜图或以图搜图。</summary>
    public ClientResult<IReadOnlyList<ImageSearchResult>> SearchImages(ImageSearchRequest request, RequestOptions? options = null)
    {
        ValidateImageSearch(request);
        var uri = DeepSeekClientUtilities.CombinePath(Endpoint, "/v1/tools/search");
        using var message = DeepSeekProtocol.CreateRequest(Pipeline, uri, "POST", request,
            DeepSeekProtocol.GetBufferedRequestOptions(options, nameof(SearchImages)));
        return ReadSearchResult<ImageSearchResult>(DeepSeekProtocol.Send(Pipeline, message, uri));
    }

    /// <summary>异步调用独立 Search API 以文搜图或以图搜图。</summary>
    public async Task<ClientResult<IReadOnlyList<ImageSearchResult>>> SearchImagesAsync(ImageSearchRequest request, RequestOptions? options = null)
    {
        ValidateImageSearch(request);
        var uri = DeepSeekClientUtilities.CombinePath(Endpoint, "/v1/tools/search");
        using var message = DeepSeekProtocol.CreateRequest(Pipeline, uri, "POST", request,
            DeepSeekProtocol.GetBufferedRequestOptions(options, nameof(SearchImagesAsync)));
        return ReadSearchResult<ImageSearchResult>(await DeepSeekProtocol.SendAsync(Pipeline, message, uri).ConfigureAwait(false));
    }

    /// <summary>抓取 HTTP(S) 网页并返回 Markdown 正文。</summary>
    public ClientResult<FetchResult> Fetch(string url, RequestOptions? options = null)
    {
        ValidateFetchUrl(url);
        var uri = DeepSeekClientUtilities.CombinePath(Endpoint, "/v1/tools/fetch");
        using var message = DeepSeekProtocol.CreateRequest(Pipeline, uri, "POST", new { url },
            DeepSeekProtocol.GetBufferedRequestOptions(options, nameof(Fetch)));
        return DeepSeekProtocol.CreateResult<FetchResult>(DeepSeekProtocol.Send(Pipeline, message, uri));
    }

    /// <summary>异步抓取 HTTP(S) 网页。</summary>
    public async Task<ClientResult<FetchResult>> FetchAsync(string url, RequestOptions? options = null)
    {
        ValidateFetchUrl(url);
        var uri = DeepSeekClientUtilities.CombinePath(Endpoint, "/v1/tools/fetch");
        using var message = DeepSeekProtocol.CreateRequest(Pipeline, uri, "POST", new { url },
            DeepSeekProtocol.GetBufferedRequestOptions(options, nameof(FetchAsync)));
        return await DeepSeekProtocol.CreateResultAsync<FetchResult>(
            await DeepSeekProtocol.SendAsync(Pipeline, message, uri).ConfigureAwait(false)).ConfigureAwait(false);
    }

    public ChatPrefixClient GetChatPrefixClient(string model) => new(Pipeline, model, Endpoint, _options);

    public CompletionsClient GetCompletionsClient(string model) => new(Pipeline, model, Endpoint, _options);

    public ModelsClient GetModelsClient() => new(Pipeline, Endpoint, _options);

    public BalanceClient GetBalanceClient() => new(Pipeline, Endpoint, _options);

    public AnthropicClient GetAnthropicClient(string model) => new(Pipeline, model, Endpoint, _options);

    private static ClientResult<IReadOnlyList<T>> ReadSearchResult<T>(ClientResult result)
    {
        var response = result.GetRawResponse();
        using var document = JsonDocument.Parse(response.Content.ToString());
        if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The search response must contain a results array.");
        }

        IReadOnlyList<T> items = JsonSerializer.Deserialize<List<T>>(
            results.GetRawText(), DeepSeekJson.SerializerOptions) ?? [];
        return ClientResult.FromValue(items, response);
    }

    private static void ValidateSearch(SearchRequest request)
    {
        ArgumentGuard.ThrowIfNull(request, nameof(request));
        ValidateSearchText(request.Query, nameof(request.Query), 128);
        ValidateSearchOptions(request.OriginalQuestion, request.Count, 128);
    }

    private static void ValidateImageSearch(ImageSearchRequest request)
    {
        ArgumentGuard.ThrowIfNull(request, nameof(request));
        const int maxTextLength = 10_000;
        var image = request.Image;
        var query = request.Query;
        if (image is null || query is not null)
        {
            ValidateSearchText(query ?? string.Empty, nameof(request.Query), maxTextLength);
        }

        ValidateSearchOptions(request.OriginalQuestion, request.Count, maxTextLength);
        if (image is null)
        {
            return;
        }

        if ((image.Url is null) == (image.Data is null))
        {
            throw new ArgumentException("Specify exactly one image URL or byte array.", nameof(request.Image));
        }

        if (image.Url is { } url && !IsValidToolUrl(url))
        {
            throw new ArgumentException("An image URL must be an HTTP(S) URL without credentials and at most 8192 characters.", nameof(request.Image));
        }

        if (image.Data is { Length: 0 or > 32 * 1024 * 1024 })
        {
            throw new ArgumentException("Image data must contain between 1 byte and 32 MiB.", nameof(request.Image));
        }

        if (image.Region is { } region &&
            !(region.XMin >= 0 && region.XMin < region.XMax && region.XMax <= 1 &&
              region.YMin >= 0 && region.YMin < region.YMax && region.YMax <= 1))
        {
            throw new ArgumentException("Image region coordinates must be in [0, 1] with each maximum greater than its minimum.", nameof(request.Image));
        }
    }

    private static void ValidateSearchOptions(string? originalQuestion, int? count, int maxTextLength)
    {
        if (originalQuestion is not null)
        {
            ValidateSearchText(originalQuestion, nameof(SearchRequest.OriginalQuestion), maxTextLength);
        }

        if (count is < 1 or > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(SearchRequest.Count), "Count must be between 1 and 50.");
        }
    }

    private static void ValidateSearchText(string text, string name, int maxCharacters)
    {
        ArgumentGuard.ThrowIfNullOrWhiteSpace(text, name);
        var characters = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++;
            }

            characters++;
        }

        if (characters > maxCharacters)
        {
            throw new ArgumentException($"Search text must contain at most {maxCharacters} Unicode characters.", name);
        }
    }

    private static void ValidateFetchUrl(string url)
    {
        ArgumentGuard.ThrowIfNullOrWhiteSpace(url, nameof(url));
        if (!IsValidToolUrl(url))
        {
            throw new ArgumentException("A Fetch URL must be an HTTP(S) URL without credentials and at most 8192 characters.", nameof(url));
        }
    }

    private static bool IsValidToolUrl(string url)
        => url.Length <= 8192 && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
}
