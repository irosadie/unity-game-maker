using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>One measured value next to the value it should have. The expected side must come from GraphicsMath, not from the code being checked.</summary>
    public struct AuditFact
    {
        public string code, label, unit, source, calculation, impact, fix; public float actual, expected, tolerance; public bool atMost;
        public bool Ok => !float.IsNaN(actual) && (atMost ? actual <= expected : Mathf.Abs(actual - expected) <= tolerance);
        static string N(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
        static string Clean(string s) => (s ?? "").Replace('\t', ' ').Replace('\n', ' ');
        public string Line() => string.Join("\t", "AUDIT", code, Ok ? "OK" : "WRONG", Clean(label), N(actual) + " " + unit, atMost ? "at most " + N(expected) + " " + unit : N(expected) + " " + unit + " +- " + N(tolerance), Clean(calculation), Clean(source), Clean(impact), Clean(fix));
    }

    /// <summary>Systems with their own maths (mirror, projector, parallax, camera effects) hand their live values to the audit through this.</summary>
    public interface IAuditSource { IEnumerable<AuditFact> Facts(); }
}
