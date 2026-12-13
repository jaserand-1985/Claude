using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using WackyTown.Tests;

// Runs each [Test] of the race and garage fixtures and prints the result (--tests). Returns the number of tests that failed.
public static class UnitTestRunner
{
    public static int Run(TextWriter output)
    {
        int ran = 0, failed = 0;
        foreach (Type fixture in new[] { typeof(StuntRaceTests), typeof(GarageTests), typeof(SavingTests), typeof(TownLayoutTests) })
        {
            foreach (MethodInfo method in fixture.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.GetCustomAttribute<TestAttribute>() == null) continue;
                ran++;
                try
                {
                    method.Invoke(Activator.CreateInstance(fixture), null);
                    output.WriteLine("PASS  " + fixture.Name + "." + method.Name);
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    output.WriteLine("FAIL  " + fixture.Name + "." + method.Name + ": " + ex.InnerException.Message);
                }
            }
        }
        output.WriteLine(ran + " tests run, " + failed + " failed.");
        return failed;
    }
}
