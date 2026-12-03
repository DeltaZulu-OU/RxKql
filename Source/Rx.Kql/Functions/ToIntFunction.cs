// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;

    [Description("toint")]
    public class ToIntFunction : ScalarFunction
    {
        /// <summary>
        ///     Empty constructor supporting Serialization/Deserialization.  DO NOT REMOVE
        /// </summary>
        public ToIntFunction()
        {
        }

        public override object GetValue(IDictionary<string, object> evt)
        {
            var value = Arguments[0].GetValue(evt);

            // KQL conversion returns null on failure and truncates numeric fractions.
            // Keep lexical parsing independent of the host culture.
            try
            {
                return value switch
                {
                    null => null,
                    int integer => integer,
                    long integer => checked((int)integer),
                    double real => checked((int)real),
                    float real => checked((int)real),
                    decimal number => checked((int)number),
                    _ => int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                        NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                        ? (object)parsed : null
                };
            }
            catch (OverflowException)
            {
                return null;
            }
        }
    }
}