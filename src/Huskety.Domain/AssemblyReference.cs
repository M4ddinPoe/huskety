using System.Reflection;

namespace Huskety.Domain;

/// <summary>Ankertyp, damit Tests die Assembly der Domain-Schicht referenzieren koennen.</summary>
public static class AssemblyReference
{
    public static Assembly Assembly => typeof(AssemblyReference).Assembly;
}
