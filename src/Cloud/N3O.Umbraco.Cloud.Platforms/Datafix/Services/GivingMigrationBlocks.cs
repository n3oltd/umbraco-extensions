using N3O.Umbraco.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Extensions;
using NestedContentKeys = N3O.Umbraco.Cloud.Platforms.GivingMigrationConstants.NestedContent;

namespace N3O.Umbraco.Cloud.Platforms;

public static class GivingMigrationBlocks {
    public static BlockItemData NewItem(IContentType elementType) {
        return new BlockItemData(Guid.NewGuid(), elementType.Key, elementType.Alias);
    }

    public static void AddValue(BlockItemData item,
                                IContentType elementType,
                                string alias,
                                object value,
                                string culture = null,
                                string segment = null) {
        var blockPropertyValue = new BlockPropertyValue();
        blockPropertyValue.Alias = alias;
        blockPropertyValue.Value = value;
        blockPropertyValue.Culture = culture;
        blockPropertyValue.Segment = segment;
        blockPropertyValue.PropertyType = elementType.CompositionPropertyTypes
                                                     .FirstOrDefault(x => x.Alias.EqualsInvariant(alias));

        item.Values.Add(blockPropertyValue);
    }

    public static string Serialize(IJsonSerializer jsonSerializer,
                                   IContentType elementType,
                                   IReadOnlyList<BlockItemData> items,
                                   IReadOnlyCollection<string> cultures) {
        foreach (var item in items) {
            item.Values = AlignValues(item.Values, cultures);
        }

        var blockValue = new BlockListValue(items.Select(x => new BlockListLayoutItem(x.Key)).ToList());
        blockValue.ContentData = items.ToList();
        blockValue.SettingsData = [];
        blockValue.Expose = items.SelectMany(x => GetExpose(x, elementType, cultures)).ToList();

        return jsonSerializer.Serialize(blockValue);
    }

    public static BlockListValue Normalise(IJsonSerializer jsonSerializer, string json) {
        try {
            var converter = new BlockListEditorDataConverter(jsonSerializer);

            if (!converter.TryDeserialize(json, out var blockEditorData)) {
                return null;
            }

            return blockEditorData.BlockValue?.ContentData == null ? null : blockEditorData.BlockValue;
        } catch (Exception) {
            return null;
        }
    }

    public static IReadOnlyList<BlockItemData> ReadContent(IJsonSerializer jsonSerializer, string json) {
        try {
            var blockValue = Normalise(jsonSerializer, json);

            if (blockValue == null) {
                return null;
            }

            var byKey = blockValue.ContentData
                                  .Where(x => x != null)
                                  .DistinctBy(x => x.Key)
                                  .ToDictionary(x => x.Key);

            var layout = blockValue.GetLayouts()?.ToList();

            if (layout == null || layout.Count == 0) {
                return byKey.Values.ToList();
            }

            return layout.Where(x => byKey.ContainsKey(x.ContentKey)).Select(x => byKey[x.ContentKey]).ToList();
        } catch (Exception) {
            return null;
        }
    }

    public static IReadOnlyList<BlockItemData> ReadNestedContent(string json) {
        JArray array;

        try {
            using (var reader = new JsonTextReader(new StringReader(json))) {
                reader.DateParseHandling = DateParseHandling.None;
                reader.FloatParseHandling = FloatParseHandling.Decimal;

                array = JArray.Load(reader);
            }
        } catch (JsonException) {
            return null;
        }

        var items = array.OfType<JObject>().ToList();

        if (items.Count != array.Count || !items.All(x => x[NestedContentKeys.ContentTypeAlias] != null)) {
            return null;
        }

        return items.Select(ReadNestedContentItem).ToList();
    }

    private static BlockItemData ReadNestedContentItem(JObject source) {
        var key = Guid.TryParse(source[NestedContentKeys.Key]?.ToString(), out var parsed) ? parsed : Guid.NewGuid();

        var item = new BlockItemData(key, Guid.Empty, source[NestedContentKeys.ContentTypeAlias].ToString());

        foreach (var property in source.Properties().Where(x => !IsNestedContentMeta(x.Name))) {
            var blockPropertyValue = new BlockPropertyValue();
            blockPropertyValue.Alias = property.Name;
            blockPropertyValue.Value = property.Value is JValue value
                                           ? value.Value
                                           : JsonNode.Parse(property.Value.ToString(Formatting.None));

            item.Values.Add(blockPropertyValue);
        }

        return item;
    }

    private static bool IsNestedContentMeta(string name) {
        return name.EqualsInvariant(NestedContentKeys.ContentTypeAlias) ||
               name.EqualsInvariant(NestedContentKeys.Key) ||
               name.EqualsInvariant(NestedContentKeys.Name);
    }

    private static List<BlockPropertyValue> AlignValues(IEnumerable<BlockPropertyValue> values,
                                                        IReadOnlyCollection<string> cultures) {
        var aligned = new List<BlockPropertyValue>();

        var groups = values.GroupBy(x => (x.Alias,
                                          Segment: x.PropertyType?.VariesBySegment() == true ? x.Segment : null));

        foreach (var group in groups) {
            var invariant = group.FirstOrDefault(x => !x.Culture.HasValue());

            if (group.First().PropertyType?.VariesByCulture() == true && cultures.HasAny()) {
                foreach (var culture in cultures) {
                    var source = group.FirstOrDefault(x => x.Culture.EqualsInvariant(culture)) ?? invariant;

                    if (source != null) {
                        aligned.Add(Copy(source, culture, group.Key.Segment));
                    }
                }
            } else {
                aligned.Add(Copy(invariant ?? group.First(), null, group.Key.Segment));
            }
        }

        return aligned;
    }

    private static BlockPropertyValue Copy(BlockPropertyValue source, string culture, string segment) {
        var copy = new BlockPropertyValue();
        copy.Alias = source.Alias;
        copy.Value = source.Value;
        copy.Culture = culture;
        copy.Segment = segment;
        copy.PropertyType = source.PropertyType;

        return copy;
    }

    private static IEnumerable<BlockItemVariation> GetExpose(BlockItemData item,
                                                             IContentType elementType,
                                                             IReadOnlyCollection<string> cultures) {
        var exposedCultures = elementType.VariesByCulture() && cultures.HasAny()
                                  ? cultures
                                  : (IEnumerable<string>) [null];

        var segments = elementType.VariesBySegment()
                           ? item.Values.Select(x => x.Segment).Concat([null]).Distinct()
                           : (IEnumerable<string>) [null];

        return exposedCultures.SelectMany(x => segments.Select(y => new BlockItemVariation(item.Key, x, y)))
                              .ToList();
    }
}
