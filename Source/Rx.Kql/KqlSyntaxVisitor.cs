// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql
{
    using Kusto.Language.Syntax;
    using System;

    // The Kusto default visitor dispatches unhandled syntax to DefaultVisit.
    // Keep the existing rejection behavior without enumerating every unsupported node.
    abstract class KqlSyntaxVisitor<T> : DefaultSyntaxVisitor<T>
    {
        protected override T DefaultVisit(SyntaxNode node)
        {
            throw new NotImplementedException();
        }
    }
}
