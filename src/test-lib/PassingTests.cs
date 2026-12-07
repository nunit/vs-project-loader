// ***********************************************************************
// Copyright (c) Charlie Poole and contributors.
// Licensed under the MIT License. See LICENSE.txt in root directory.
// ***********************************************************************

using NUnit.Framework;

namespace TestLib
{
    public class PassingTests
    {
        [Test]
        public void Addition() => Assert.That(2 + 2, Is.EqualTo(4));

        [Test]
        public void Concatenation() => Assert.That("ab" + "cd", Is.EqualTo("abcd"));

        [TestCase(1, 2, 3)]
        [TestCase(2, 3, 5)]
        public void Sum(int x, int y, int sum) => Assert.That(x + y, Is.EqualTo(sum));
    }
}
