// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql
{
    using System.Collections.Generic;
    using System.ComponentModel;

    [Description("todatetime")]
    public class ToDatetimeFunction : ScalarFunction
    {
        /// <summary>
        ///     Empty constructor supporting Serialization/Deserialization.  DO NOT REMOVE
        /// </summary>
        public ToDatetimeFunction()
        {
        }

        public override object GetValue(IDictionary<string, object> evt)
        {
            // Preserve typed instants without a culture-dependent text round trip.
            // Source-specific interpretation of unzoned/local evidence belongs
            // to the acquisition and declaration boundary, not this function.
            switch (Arguments[0].GetValue(evt))
            {
                case DateTime value when value.Kind == DateTimeKind.Utc:
                    return value;
                case DateTimeOffset value:
                    return value.UtcDateTime;
                case string text when DateTimeParser.TryParseDatetime(text.Trim('"', ' ', '\''), out var parsed):
                    return parsed.UtcDateTime;
                default:
                    // KQL todatetime returns null for ordinary conversion failure.
                    return null;
            }
        }
    }
}
