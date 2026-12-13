// Stand-ins for the NUnit attributes and asserts that StuntRaceTests uses, so the test file also runs here without Unity
// (RaceTestRunner.cs runs it with --race-tests). Unity uses the real NUnit.
using System;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    public sealed class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }

    public static class Assert
    {
        public static void AreEqual(object expected, object actual, string message = null)
        {
            if (object.Equals(expected, actual)) return;
            Fail("expected " + expected + " but was " + actual, message);
        }

        public static void AreEqual(double expected, double actual, double delta, string message = null)
        {
            if (Math.Abs(expected - actual) <= delta) return;
            Fail("expected " + expected + " but was " + actual, message);
        }

        public static void IsTrue(bool condition, string message = null)
        {
            if (!condition) Fail("expected true", message);
        }

        public static void IsFalse(bool condition, string message = null)
        {
            if (condition) Fail("expected false", message);
        }

        public static void IsNull(object value, string message = null)
        {
            if (value != null) Fail("expected null", message);
        }

        public static void IsNotNull(object value, string message = null)
        {
            if (value == null) Fail("expected a value", message);
        }

        static void Fail(string detail, string message)
        {
            throw new AssertionException(message == null ? detail : message + ": " + detail);
        }
    }
}
