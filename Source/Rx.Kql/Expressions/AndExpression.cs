// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql.Expressions
{
    using System.Collections.Generic;
    using System.Reactive.Kql.ExceptionTypes;

    [Operator("and")]
    public class AndExpression : BinaryExpression
    {
        public AndExpression()
        {
        }

        public override object GetValue(IDictionary<string, object> evt)
        {
            var left = Left.GetValue(evt);
            var right = Right.GetValue(evt);
            bool? leftBool = null;
            bool? rightBool = null;
            if (left != null)
            {
                if (!RxKqlCommonFunctions.TryConvert<bool>(left, out var converted))
                    throw new EvaluationTypeMismatchException($"Cannot convert value {left} to bool");
                leftBool = converted;
            }
            if (right != null)
            {
                if (!RxKqlCommonFunctions.TryConvert<bool>(right, out var converted))
                    throw new EvaluationTypeMismatchException($"Cannot convert value {right} to bool");
                rightBool = converted;
            }

            // Nullable Boolean operators implement KQL's three-valued truth table.
            return leftBool & rightBool;
        }
    }
}