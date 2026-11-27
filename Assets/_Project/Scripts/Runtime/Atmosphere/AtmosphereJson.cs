using UnityEngine;

namespace Game.Atmosphere
{
    public static class AtmosphereJson
    {
        public static bool TryParse(string json, out AtmosphereDefinition definition, out string error)
        {
            definition = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Atmosfer verisi boş.";
                return false;
            }

            try
            {
                definition = JsonUtility.FromJson<AtmosphereDefinition>(json);
            }
            catch (System.Exception exception)
            {
                error = exception.Message;
                return false;
            }

            if (definition == null || string.IsNullOrWhiteSpace(definition.id))
            {
                definition = null;
                error = "Atmosfer kimliği eksik.";
                return false;
            }

            if (!ColorUtility.TryParseHtmlString(definition.ambientColor, out _))
            {
                definition = null;
                error = "Ortam ışığı rengi #RRGGBB biçiminde değil.";
                return false;
            }

            definition.layers ??= System.Array.Empty<AtmosphereLayerDefinition>();
            foreach (AtmosphereLayerDefinition layer in definition.layers)
            {
                if (layer == null) continue;
                if (string.IsNullOrWhiteSpace(layer.tint)) layer.tint = "#FFFFFF";
                if (string.IsNullOrWhiteSpace(layer.anchor)) layer.anchor = "world";
            }
            MarkOptionalLayerFields(json, definition.layers);
            foreach (AtmosphereLayerDefinition layer in definition.layers)
            {
                if (layer != null && layer.anchor != "world" && layer.anchor != "viewBottom")
                {
                    definition = null;
                    error = "Atmosfer katmanı anchor değeri world veya viewBottom olmalı.";
                    return false;
                }
            }
            return true;
        }

        public static bool TryParseColor(string html, out Color color) => ColorUtility.TryParseHtmlString(html, out color);

        static void MarkOptionalLayerFields(string json, AtmosphereLayerDefinition[] layers)
        {
            int arrayStart = FindRootPropertyValue(json, "layers");
            if (arrayStart < 0 || json[arrayStart] != '[') return;

            int index = arrayStart + 1;
            int layerIndex = 0;
            while (index < json.Length && layerIndex < layers.Length)
            {
                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] == ']') return;
                int valueStart = index;
                int valueEnd = SkipValue(json, index);
                if (valueEnd <= valueStart) return;
                if (json[valueStart] == '{')
                {
                    layers[layerIndex].hasParallaxY = HasDirectProperty(json, valueStart, valueEnd, "parallaxY");
                    layerIndex++;
                }
                index = valueEnd;
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',') index++;
            }
        }

        static int FindRootPropertyValue(string json, string propertyName)
        {
            int index = 0;
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index++] != '{') return -1;
            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] == '}') return -1;
                string key = ReadString(json, ref index);
                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index++] != ':') return -1;
                SkipWhitespace(json, ref index);
                if (key == propertyName) return index;
                index = SkipValue(json, index);
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',') index++;
            }
            return -1;
        }

        static bool HasDirectProperty(string json, int objectStart, int objectEnd, string propertyName)
        {
            int index = objectStart + 1;
            while (index < objectEnd)
            {
                SkipWhitespace(json, ref index);
                if (index >= objectEnd || json[index] == '}') return false;
                string key = ReadString(json, ref index);
                SkipWhitespace(json, ref index);
                if (index >= objectEnd || json[index++] != ':') return false;
                SkipWhitespace(json, ref index);
                if (key == propertyName) return true;
                index = SkipValue(json, index);
                SkipWhitespace(json, ref index);
                if (index < objectEnd && json[index] == ',') index++;
            }
            return false;
        }

        static string ReadString(string json, ref int index)
        {
            if (index >= json.Length || json[index++] != '"') return string.Empty;
            int start = index;
            bool escaped = false;
            while (index < json.Length)
            {
                char character = json[index++];
                if (character == '"' && !escaped)
                    return json.Substring(start, index - start - 1);
                if (character == '\\' && !escaped) escaped = true;
                else escaped = false;
            }
            return string.Empty;
        }

        static int SkipValue(string json, int index)
        {
            if (index >= json.Length) return index;
            char first = json[index];
            if (first != '{' && first != '[' && first != '"')
            {
                while (index < json.Length && json[index] != ',' && json[index] != '}' && json[index] != ']') index++;
                return index;
            }

            if (first == '"')
            {
                index++;
                bool escaped = false;
                while (index < json.Length)
                {
                    char character = json[index++];
                    if (character == '"' && !escaped) return index;
                    if (character == '\\' && !escaped) escaped = true;
                    else escaped = false;
                }
                return index;
            }

            int depth = 0;
            bool inString = false;
            bool isEscaped = false;
            while (index < json.Length)
            {
                char character = json[index++];
                if (inString)
                {
                    if (character == '"' && !isEscaped) inString = false;
                    if (character == '\\' && !isEscaped) isEscaped = true;
                    else isEscaped = false;
                    continue;
                }
                if (character == '"') inString = true;
                else if (character == '{' || character == '[') depth++;
                else if (character == '}' || character == ']')
                {
                    depth--;
                    if (depth == 0) return index;
                }
            }
            return index;
        }

        static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index])) index++;
        }
    }
}
