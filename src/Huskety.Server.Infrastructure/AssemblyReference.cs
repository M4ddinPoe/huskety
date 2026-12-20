using System.Reflection;

namespace Huskety.Server.Infrastructure;

/// <summary>Ankertyp, damit Tests die Assembly der Server-Infrastructure-Schicht referenzieren koennen.</summary>
public static class AssemblyReference
{
    public static Assembly Assembly => typeof(AssemblyReference).Assembly;
}
