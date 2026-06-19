using System;

namespace LRT.Smith.Database.Editor
{
    public class EntriesNotFoundException : Exception
    {
        public Type RepositoryType { get; }

        public EntriesNotFoundException(Type repositoryType)
            : base($"[Entries] attribute not found in '{repositoryType.Name}'. " +
                   $"Mark a List<T> field with [Entries].")
        {
            RepositoryType = repositoryType;
        }
    }

    public class InvalidEntriesTypeException : Exception
    {
        public Type RepositoryType { get; }
        public Type ActualType { get; }

        public InvalidEntriesTypeException(Type repositoryType, Type actualType)
            : base($"Field marked [Entries] in '{repositoryType.Name}' must be a List<T>, " +
                   $"but found '{actualType.Name}'.")
        {
            RepositoryType = repositoryType;
            ActualType = actualType;
        }
    }

    public class EmptyHeaderDataException : Exception
    {
        public Type RepositoryType { get; }
        public Type EntryType { get; }

        public EmptyHeaderDataException(Type repositoryType, Type entryType)
            : base($"No visible fields found in '{entryType.Name}' for repository '{repositoryType.Name}'. " +
                   $"All fields may be marked [HideInDatabase], or the type has no public instance fields.")
        {
            RepositoryType = repositoryType;
            EntryType = entryType;
        }
    }

    public class MissingSingletonInstanceException : Exception
    {
        public Type RepositoryType { get; }

        public MissingSingletonInstanceException(Type repositoryType)
            : base($"No static 'Instance' field found on LazySingletonScriptableObject<{repositoryType.Name}>. " +
                   $"Ensure the class exposes a public static Instance field.")
        {
            RepositoryType = repositoryType;
        }
    }

    public class NullSingletonInstanceException : Exception
    {
        public Type RepositoryType { get; }

        public NullSingletonInstanceException(Type repositoryType)
            : base($"LazySingletonScriptableObject<{repositoryType.Name}>.Instance is null. " +
                   $"Make sure the ScriptableObject asset exists and is loaded.")
        {
            RepositoryType = repositoryType;
        }
    }

    public class InvalidRepositoryBaseClassException : Exception
    {
        public Type RepositoryType { get; }

        public InvalidRepositoryBaseClassException(Type repositoryType)
            : base($"'{repositoryType.Name}' must inherit from " +
                   $"LazySingletonScriptableObject<{repositoryType.Name}>.")
        {
            RepositoryType = repositoryType;
        }
    }
}