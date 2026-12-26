using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Example.Data.Online
{
    /// <summary>
    /// Writes one flat JSON object and leaves out null values. JsonUtility cannot do that: it
    /// writes "" and 0, which the server's strict decoder rejects.
    /// </summary>
    public static class Json
    {
        public static string Object(params (string key, object value)[] fields)
        {
            var parts = new List<string>(fields.Length);
            foreach (var (key, value) in fields)
                if (value != null) parts.Add($"{Quote(key)}:{Value(value)}");
            return "{" + string.Join(",", parts) + "}";
        }

        private static string Value(object value) => value switch
        {
            string text => Quote(text),
            bool flag => flag ? "true" : "false",
            float number => number.ToString("0.###", CultureInfo.InvariantCulture),
            _ => System.Convert.ToString(value, CultureInfo.InvariantCulture)
        };

        public static string Quote(string text)
        {
            var result = new StringBuilder("\"");
            foreach (var letter in text)
            {
                if (letter == '"' || letter == '\\') result.Append('\\').Append(letter);
                else if (letter < ' ') result.AppendFormat("\\u{0:x4}", (int)letter);
                else result.Append(letter);
            }
            return result.Append('"').ToString();
        }
    }
}
