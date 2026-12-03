// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

using System.ComponentModel;

namespace System.Reactive.Kql.Expressions
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;

    [Description("in")]
    public class InExpression : ScalarValue
    {
        public bool CaseInsensitive { get; set; }

        public ScalarValue Left { get; set; }
        public List<ScalarValue> Right { get; set; }

        public override object GetValue(IDictionary<string, object> evt)
        {
            return EvaluateMembership(Left.GetValue(evt), Right.Select(s => s.GetValue(evt)), CaseInsensitive);
        }

        internal static bool? EvaluateMembership(object left, IEnumerable<object> right, bool caseInsensitive)
        {
            bool unknown = false;
            foreach (var value in right)
            {
                if (left == null && value == null)
                {
                    unknown = true;
                    continue;
                }

                if (left == null || value == null)
                    continue;

                bool match = caseInsensitive
                    ? string.Compare(left.ToString(), value.ToString(), true, CultureInfo.InvariantCulture) == 0
                    : EqualsExpression.TryNumericEquality(left, value, out var equal)
                        ? equal
                        : RxKqlCommonFunctions.TryConvert(value, left.GetType(), out var converted) && left.Equals(converted);
                if (match)
                    return true;
            }

            // Membership is a logical OR of nullable equality comparisons.
            return unknown ? (bool?)null : false;
        }

        public override string ToString()
        {
            string prefix = string.Empty;
            StringBuilder sb = new StringBuilder(Left.ToString());
            sb.Append($" in{(CaseInsensitive ? "~" : string.Empty)} (");
            foreach (var v in Right)
            {
                sb.Append(prefix);
                prefix = ", ";
                sb.Append($"\"{v}\"");
            }
            sb.Append(")");
            return sb.ToString();
        }
    }
}