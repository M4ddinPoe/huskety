using System.Reflection;

namespace Huskety.App.Application;

/// <summary>Ankertyp, damit Tests die Assembly der App-Application-Schicht referenzieren koennen.</summary>
public static class AssemblyReference
{
    public static Assembly Assembly => typeof(AssemblyReference).Assembly;
}
