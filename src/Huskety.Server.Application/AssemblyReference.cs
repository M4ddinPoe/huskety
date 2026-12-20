using System.Reflection;

namespace Huskety.Server.Application;

/// <summary>Ankertyp, damit Tests die Assembly der Server-Application-Schicht referenzieren koennen.</summary>
public static class AssemblyReference
{
    public static Assembly Assembly => typeof(AssemblyReference).Assembly;
}
