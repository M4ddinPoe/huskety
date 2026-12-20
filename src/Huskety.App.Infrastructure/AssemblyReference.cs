using System.Reflection;

namespace Huskety.App.Infrastructure;

/// <summary>Ankertyp, damit Tests die Assembly der App-Infrastructure-Schicht referenzieren koennen.</summary>
public static class AssemblyReference
{
    public static Assembly Assembly => typeof(AssemblyReference).Assembly;
}
