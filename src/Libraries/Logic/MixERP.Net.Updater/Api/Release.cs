using Markdig;
using MixERP.Net.Common;
using System;
using System.Collections.Generic;

namespace MixERP.Net.Updater.Api
{
    public class Release
    {
        // PHP Markdown Extra equivalent of the legacy MarkdownDeep ExtraMode (tables, fenced code [core], footnotes,
        // definition lists, abbreviations, {#id .class} header attributes); raw HTML passes through, matching SafeMode = false.
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables()
            .UseFootnotes()
            .UseDefinitionLists()
            .UseAbbreviations()
            .UseGenericAttributes()
            .Build();

        public string Id { get; set; }
        public string Name { get; set; }
        public string TagName { get; set; }
        public string Body { get; set; }
        public bool Draft { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public IEnumerable<Asset> Assets { get; set; }

        public static Release Parse(dynamic toParse, string assetsKey)
        {
            List<Asset> assets = new List<Asset>();

            foreach(dynamic asset in toParse[assetsKey])
            {
                assets.Add(Asset.Parse(asset));
            }

            var release = new Release
            {
                Assets = assets,
                CreatedAt = Conversion.TryCastDate(toParse[Config.CreatedAtKey]),
                Draft = toParse[Config.DraftKey],
                Id = toParse[Config.IdKey],
                Name = toParse[Config.NameKey],
                TagName = toParse[Config.TagNameKey],
                Body = toParse[Config.BodyKey],
                PublishedAt = Conversion.TryCastDate(toParse[Config.PublishedAtKey])
            };

            release.Body = ParseMarkdown(release.Body);
            return release;
        }

        private static string ParseMarkdown(string markdown)
        {
            // A GitHub release body can be null; render it as empty output.
            return Markdown.ToHtml(markdown ?? string.Empty, Pipeline);
        }
    }
}