using System.Reflection;
using AutoMapper;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Common.Extensions;

public static class MappingExtensions
{
    public static void ApplyMappingsFromAssembly(this Profile profile, Assembly assembly)
    {
        foreach (var type in assembly.GetTypes()
                     .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters)
                     .OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            var contracts = type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMapTo<>))
                .OrderBy(i => i.FullName, StringComparer.Ordinal)
                .ToArray();
            if (contracts.Length == 0) continue;

            // One implementation can serve several contracts. Explicit and default methods
            // have distinct interface targets and must each run once.
            var instance = Activator.CreateInstance(type, nonPublic: true)!;
            var invoked = new HashSet<MethodInfo>();
            foreach (var contract in contracts)
            {
                var map = type.GetInterfaceMap(contract);
                var index = Array.FindIndex(map.InterfaceMethods, m => m.Name == nameof(IMapTo<object>.Mapping));
                if (invoked.Add(map.TargetMethods[index]))
                    map.InterfaceMethods[index].Invoke(instance, [profile]);
            }
        }
    }
}
