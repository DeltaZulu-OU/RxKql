// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql.Expressions
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Text;

    [Description("!in")]
    public class NotInExpression : ScalarValue
    {
        public bool CaseInsensitive { get; set; }

        public ScalarValue Left { get; set; }

        public List<ScalarValue> Right { get; set; }

        public override object GetValue(IDictionary<string, object> evt)
        {
            // Negating nullable membership also preserves an unknown result.
            return !InExpression.EvaluateMembership(Left.GetValue(evt), Right.Select(s => s.GetValue(evt)), CaseInsensitive);
        }

        public override string ToString()
        {
            string prefix = string.Empty;
            StringBuilder sb = new StringBuilder(Left.ToString());
            sb.Append($" !in{(CaseInsensitive ? "~" : string.Empty)} (");
            foreach (var v in Right)
            {
                sb.Append(prefix);
                prefix = ", ";
                sb.Append(v);
            }
            sb.Append(")");
            return sb.ToString();
        }
    }
}