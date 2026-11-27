using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Level
{
    public static class LevelThemeJsonParser
    {
        public static LevelThemeData Parse(string json)
        {
            var root = new JsonReader(json).Read() as Dictionary<string, object>;
            if (root == null) throw new FormatException("Tema JSON kökü nesne olmalı.");
            var theme = new LevelThemeData
            {
                Id = String(root, "id"),
                PixelsPerUnit = Integer(root, "pixelsPerUnit")
            };

            var sheets = Object(root, "sheets");
            foreach (var pair in sheets)
            {
                var sheet = pair.Value as Dictionary<string, object>;
                if (sheet == null) throw new FormatException($"'{pair.Key}' sayfası nesne olmalı.");
                theme.Sheets.Add(pair.Key, new LevelThemeSheet
                {
                    Path = String(sheet, "path"),
                    TileSize = Integer(sheet, "tileSize")
                });
            }

            var surfaces = Object(root, "surfaces");
            foreach (var pair in surfaces)
            {
                var surfaceObject = pair.Value as Dictionary<string, object>;
                if (surfaceObject == null) throw new FormatException($"'{pair.Key}' yüzeyi nesne olmalı.");
                var surface = new LevelThemeSurface { Sheet = String(surfaceObject, "sheet") };
                ReadTileSet(surfaceObject, "fill", surface.Fill, surface.FillWeights,
                    surface.FillPattern, out surface.FillPatternWidth, out surface.FillPatternHeight);
                if (surfaceObject.TryGetValue("rules", out var rulesValue))
                {
                    var rules = rulesValue as Dictionary<string, object>;
                    if (rules == null) throw new FormatException($"'{pair.Key}.rules' nesne olmalı.");
                    foreach (var rule in rules)
                    {
                        if (!int.TryParse(rule.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mask) || mask < 0 || mask > 15)
                            throw new FormatException($"Geçersiz karo maskesi: {rule.Key}.");
                        var variants = new List<LevelThemeTile>();
                        var weights = new List<int>();
                        var pattern = new List<LevelThemeTile>();
                        ReadTileSet(rule.Value, variants, weights, pattern, out int patternWidth, out int patternHeight);
                        if (patternWidth > 0)
                        {
                            surface.RulePatterns.Add(mask, pattern);
                            surface.RulePatternSizes.Add(mask, (patternWidth, patternHeight));
                        }
                        else
                        {
                            surface.Rules.Add(mask, variants);
                            if (weights.Count > 0) surface.RuleWeights.Add(mask, weights);
                        }
                    }
                }
                theme.Surfaces.Add(pair.Key, surface);
            }

            if (string.IsNullOrWhiteSpace(theme.Id) || theme.PixelsPerUnit <= 0 || theme.Sheets.Count == 0 || theme.Surfaces.Count == 0)
                throw new FormatException("Tema id, pixelsPerUnit, sheets ve surfaces alanları geçerli olmalı.");
            foreach (var surface in theme.Surfaces)
            {
                if (!theme.Sheets.ContainsKey(surface.Value.Sheet) || (surface.Value.Fill.Count == 0 && surface.Value.FillPattern.Count == 0))
                    throw new FormatException($"'{surface.Key}' yüzeyinin sayfası veya dolgu karosu eksik.");
            }
            return theme;
        }

        static void ReadTileSet(Dictionary<string, object> owner, string key, List<LevelThemeTile> variants,
            List<int> weights, List<LevelThemeTile> pattern, out int patternWidth, out int patternHeight)
        {
            if (!owner.TryGetValue(key, out var value)) throw new FormatException($"'{key}' alanı eksik.");
            ReadTileSet(value, variants, weights, pattern, out patternWidth, out patternHeight);
        }

        static void ReadTileSet(object value, List<LevelThemeTile> variants, List<int> weights,
            List<LevelThemeTile> pattern, out int patternWidth, out int patternHeight)
        {
            patternWidth = 0;
            patternHeight = 0;
            if (value is Dictionary<string, object> data)
            {
                if (data.TryGetValue("pattern", out var patternValue))
                {
                    var rows = patternValue as List<object>;
                    if (rows == null || rows.Count == 0) throw new FormatException("Makro desen satırları boş veya hatalı.");
                    patternHeight = rows.Count;
                    foreach (var rowValue in rows)
                    {
                        var row = rowValue as List<object>;
                        if (row == null || row.Count == 0 || (patternWidth != 0 && row.Count != patternWidth))
                            throw new FormatException("Makro desen satırları eşit uzunlukta olmalı.");
                        patternWidth = row.Count;
                        foreach (var tileValue in row) pattern.Add(Tile(tileValue));
                    }
                    return;
                }
                if (!data.TryGetValue("variants", out var variantsValue)) throw new FormatException("Varyant nesnesinde variants alanı eksik.");
                ReadVariants(variantsValue, variants);
                if (data.TryGetValue("weights", out var weightsValue))
                {
                    var values = weightsValue as List<object>;
                    if (values == null || values.Count != variants.Count) throw new FormatException("weights sayısı variants ile eşleşmeli.");
                    foreach (var item in values)
                    {
                        int weight = Number(item);
                        if (weight <= 0) throw new FormatException("Ağırlıklar pozitif olmalı.");
                        weights.Add(weight);
                    }
                }
                return;
            }
            ReadVariants(value, variants);
        }

        static void ReadVariants(object value, List<LevelThemeTile> tiles)
        {
            var values = value as List<object>;
            if (values == null || values.Count == 0) throw new FormatException("Karo listesi boş veya hatalı.");
            foreach (var item in values) tiles.Add(Tile(item));
        }

        static LevelThemeTile Tile(object value)
        {
            var pair = value as List<object>;
            if (pair == null || pair.Count != 2) throw new FormatException("Karo koordinatı [sütun,satır] biçiminde olmalı.");
            return new LevelThemeTile(Number(pair[0]), Number(pair[1]));
        }

        static Dictionary<string, object> Object(Dictionary<string, object> owner, string key)
        {
            if (!owner.TryGetValue(key, out var value) || !(value is Dictionary<string, object> result))
                throw new FormatException($"'{key}' nesnesi eksik veya hatalı.");
            return result;
        }

        static string String(Dictionary<string, object> owner, string key)
        {
            if (!owner.TryGetValue(key, out var value) || !(value is string result)) throw new FormatException($"'{key}' metni eksik veya hatalı.");
            return result;
        }

        static int Integer(Dictionary<string, object> owner, string key)
        {
            if (!owner.TryGetValue(key, out var value)) throw new FormatException($"'{key}' sayısı eksik.");
            return Number(value);
        }

        static int Number(object value)
        {
            if (value is double number && number == Math.Truncate(number) && number >= int.MinValue && number <= int.MaxValue) return (int)number;
            throw new FormatException("Tema sayısal alanı tam sayı olmalı.");
        }

        sealed class JsonReader
        {
            readonly string _text;
            int _index;

            public JsonReader(string text) { _text = text ?? throw new ArgumentNullException(nameof(text)); }

            public object Read()
            {
                SkipSpace();
                object value = ReadValue();
                SkipSpace();
                if (_index != _text.Length) Fail("Beklenmeyen JSON verisi");
                return value;
            }

            object ReadValue()
            {
                SkipSpace();
                if (_index >= _text.Length) return FailValue<object>("JSON beklenmedik biçimde bitti");
                char c = _text[_index];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == '-' || char.IsDigit(c)) return ReadNumber();
                if (ReadLiteral("true")) return true;
                if (ReadLiteral("false")) return false;
                if (ReadLiteral("null")) return null;
                return FailValue<object>("Geçersiz JSON değeri");
            }

            Dictionary<string, object> ReadObject()
            {
                _index++;
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipSpace();
                if (Take('}')) return result;
                while (true)
                {
                    SkipSpace();
                    if (_index >= _text.Length || _text[_index] != '"') return FailValue<Dictionary<string, object>>("Nesne anahtarı metin olmalı");
                    string key = ReadString();
                    SkipSpace();
                    Require(':');
                    if (!result.TryAdd(key, ReadValue())) return FailValue<Dictionary<string, object>>($"Yinelenen JSON anahtarı: {key}");
                    SkipSpace();
                    if (Take('}')) return result;
                    Require(',');
                }
            }

            List<object> ReadArray()
            {
                _index++;
                var result = new List<object>();
                SkipSpace();
                if (Take(']')) return result;
                while (true)
                {
                    result.Add(ReadValue());
                    SkipSpace();
                    if (Take(']')) return result;
                    Require(',');
                }
            }

            string ReadString()
            {
                Require('"');
                var result = new StringBuilder();
                while (_index < _text.Length)
                {
                    char c = _text[_index++];
                    if (c == '"') return result.ToString();
                    if (c < 0x20) return FailValue<string>("JSON metninde kontrol karakteri var");
                    if (c != '\\') { result.Append(c); continue; }
                    if (_index >= _text.Length) return FailValue<string>("Eksik kaçış dizisi");
                    char escape = _text[_index++];
                    switch (escape)
                    {
                        case '"': result.Append('"'); break;
                        case '\\': result.Append('\\'); break;
                        case '/': result.Append('/'); break;
                        case 'b': result.Append('\b'); break;
                        case 'f': result.Append('\f'); break;
                        case 'n': result.Append('\n'); break;
                        case 'r': result.Append('\r'); break;
                        case 't': result.Append('\t'); break;
                        case 'u':
                            if (_index + 4 > _text.Length || !ushort.TryParse(_text.Substring(_index, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code)) return FailValue<string>("Hatalı Unicode kaçışı");
                            result.Append((char)code);
                            _index += 4;
                            break;
                        default: return FailValue<string>("Geçersiz kaçış karakteri");
                    }
                }
                return FailValue<string>("Kapanmayan JSON metni");
            }

            double ReadNumber()
            {
                int start = _index;
                while (_index < _text.Length && "-+0123456789.eE".IndexOf(_text[_index]) >= 0) _index++;
                if (!double.TryParse(_text.Substring(start, _index - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) return FailValue<double>("Hatalı JSON sayısı");
                return number;
            }

            bool ReadLiteral(string literal)
            {
                if (_index + literal.Length > _text.Length || string.CompareOrdinal(_text, _index, literal, 0, literal.Length) != 0) return false;
                _index += literal.Length;
                return true;
            }

            void SkipSpace() { while (_index < _text.Length && char.IsWhiteSpace(_text[_index])) _index++; }
            bool Take(char expected) { if (_index >= _text.Length || _text[_index] != expected) return false; _index++; return true; }
            void Require(char expected) { if (!Take(expected)) Fail($"'{expected}' bekleniyordu"); }
            void Fail(string message) => throw new FormatException($"Tema JSON hatası ({_index}): {message}.");
            T FailValue<T>(string message) => throw new FormatException($"Tema JSON hatası ({_index}): {message}.");
        }
    }
}
