using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using WackyTown.Tests;

// Runs each [Test] of StuntRaceTests and prints the result (--race-tests). Returns the number of tests that failed.
public static class RaceTestRunner
{
    public static int Run(TextWriter output)
    {
        int ran = 0, failed = 0;
        Type fixture = typeof(StuntRaceTests);
        foreach (MethodInfo method in fixture.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            if (method.GetCustomAttribute<TestAttribute>() == null) continue;
            ran++;
            try
            {
                method.Invoke(Activator.CreateInstance(fixture), null);
                output.WriteLine("PASS  " + method.Name);
            }
            catch (TargetInvocationException ex)
            {
                failed++;
                output.WriteLine("FAIL  " + method.Name + ": " + ex.InnerException.Message);
            }
        }
        output.WriteLine(ran + " tests run, " + failed + " failed.");
        return failed;
    }
}
