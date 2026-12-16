using Spectre.Console.Cli;

namespace PZSE.CLI.Infrastructure;

public sealed class SimpleTypeRegistrar : ITypeRegistrar
{
    private readonly Dictionary<Type, List<Func<object>>> _registrations = [];

    public void Register(Type service, Type implementation)
    {
        Add(service, () => CreateInstance(implementation));
    }

    public void RegisterInstance(Type service, object implementation)
    {
        Add(service, () => implementation);
    }

    public void RegisterLazy(Type service, Func<object> factory)
    {
        Add(service, factory);
    }

    private void Add(Type service, Func<object> factory)
    {
        if (!_registrations.TryGetValue(service, out List<Func<object>>? list))
        {
            list = [];
            _registrations[service] = list;
        }

        list.Add(factory);
    }

    public ITypeResolver Build() => new SimpleTypeResolver(_registrations);

    private object CreateInstance(Type type)
    {
        var ctors = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length);
        foreach (var ctor in ctors)
        {
            var parameters = ctor.GetParameters();
            object?[] args = new object?[parameters.Length];
            bool ok = true;

            for (int i = 0; i < parameters.Length; i++)
            {
                Type paramType = parameters[i].ParameterType;
                if (_registrations.TryGetValue(paramType, out List<Func<object>>? factories) && factories.Count > 0)
                {
                    args[i] = factories[^1]();
                }
                else if (parameters[i].HasDefaultValue)
                {
                    args[i] = parameters[i].DefaultValue;
                }
                else
                {
                    ok = false;
                    break;
                }
            }

            if (ok) return ctor.Invoke(args);
        }

        return Activator.CreateInstance(type)
            ?? throw new InvalidOperationException($"Unable to construct {type.FullName}.");
    }

    private sealed class SimpleTypeResolver(IReadOnlyDictionary<Type, List<Func<object>>> registrations) : ITypeResolver
    {
        public object? Resolve(Type? type)
        {
            if (type is null) return null;

            if (registrations.TryGetValue(type, out List<Func<object>>? factories) && factories.Count > 0)
            {
                return factories[^1]();
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                Type elementType = type.GetGenericArguments()[0];
                if (registrations.TryGetValue(elementType, out List<Func<object>>? itemFactories))
                {
                    Array array = Array.CreateInstance(elementType, itemFactories.Count);
                    for (int i = 0; i < itemFactories.Count; i++)
                    {
                        array.SetValue(itemFactories[i](), i);
                    }
                    return array;
                }

                return Array.CreateInstance(elementType, 0);
            }

            return null;
        }
    }
}
