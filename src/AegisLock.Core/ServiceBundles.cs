namespace AegisLock.Core;

public static class ServiceBundles
{
    public static readonly IReadOnlyList<ServiceBundle> All = new List<ServiceBundle>
    {
        new()
        {
            Id = "gemini",
            Name = "Gemini & AI Studio",
            Desc = "Gemini web app, AI Studio & MakerSuite APIs",
            Domains = new()
            {
                "gemini.google.com",
                "aistudio.google.com",
                "bard.google.com",
                "generativelanguage.googleapis.com",
                "alkalimakersuite-pa.clients6.google.com",
            }
        },
        new()
        {
            Id = "google-core",
            Name = "Google Auth & CDN",
            Desc = "Sign-in, avatars, fonts & static Google infrastructure",
            Domains = new()
            {
                "accounts.google.com",
                "accounts.youtube.com",
                "myaccount.google.com",
                "gstatic.com",
                "fonts.googleapis.com",
                "fonts.gstatic.com",
                "googleusercontent.com",
                "lh3.googleusercontent.com",
                "apis.google.com",
                "clients2.google.com",
                "clients6.google.com",
                "content.googleapis.com",
                "waa-pa.clients6.google.com",
                "signaler-pa.clients6.google.com",
                "ogads-pa.clients6.google.com",
            }
        },
        new()
        {
            Id = "youtube",
            Name = "YouTube Full",
            Desc = "Video streaming CDN, thumbnails, avatars, API & embeds",
            Domains = new()
            {
                "youtube.com",
                "youtu.be",
                "googlevideo.com",
                "ytimg.com",
                "ggpht.com",
                "youtubei.googleapis.com",
                "youtube.googleapis.com",
                "jnn-pa.googleapis.com",
                "youtube-nocookie.com",
            }
        },
        new()
        {
            Id = "github",
            Name = "GitHub",
            Desc = "Repositories, releases, docs & raw assets",
            Domains = new()
            {
                "github.com",
                "githubusercontent.com",
                "githubassets.com",
            }
        },
        new()
        {
            Id = "wikipedia",
            Name = "Wikipedia",
            Desc = "Encyclopedia & Wikimedia static media",
            Domains = new()
            {
                "wikipedia.org",
                "wikimedia.org",
            }
        },
        new()
        {
            Id = "khan",
            Name = "Khan Academy",
            Desc = "Lessons, exercises & CDN assets",
            Domains = new()
            {
                "khanacademy.org",
                "kastatic.org",
            }
        },
        new()
        {
            Id = "notion",
            Name = "Notion",
            Desc = "Notes workspace & file CDN",
            Domains = new()
            {
                "notion.so",
                "notion.site",
                "notion-static.com",
            }
        },
        new()
        {
            Id = "stackoverflow",
            Name = "Stack Overflow",
            Desc = "Q&A docs & static CDN",
            Domains = new()
            {
                "stackoverflow.com",
                "stackexchange.com",
                "sstatic.net",
            }
        },
    };

    public static List<string> ExpandDomains(FocusProfile profile)
    {
        var result = new LinkedHashSet();
        foreach (var bundleId in profile.EnabledBundles)
        {
            var b = All.FirstOrDefault(x => string.Equals(x.Id, bundleId, StringComparison.OrdinalIgnoreCase));
            if (b is null) continue;
            foreach (var d in b.Domains)
            {
                var norm = ProcessFilter.NormalizeDomain(d);
                if (!string.IsNullOrEmpty(norm))
                    result.Add(norm);
            }
        }
        foreach (var d in profile.CustomDomains)
        {
            var norm = ProcessFilter.NormalizeDomain(d);
            if (!string.IsNullOrEmpty(norm))
                result.Add(norm);
        }
        return result.ToList();
    }

    private sealed class LinkedHashSet
    {
        private readonly HashSet<string> _seen = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _items = new();
        public void Add(string value)
        {
            if (_seen.Add(value))
                _items.Add(value);
        }
        public List<string> ToList() => _items;
    }
}
