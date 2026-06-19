using System;
using UnityEngine;

namespace LRT.Smith.Database
{
    [AttributeUsage(AttributeTargets.Class)]
    public class RepositoryAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public class DataAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class FlexAttribute : Attribute 
    { 
        public int Weight { get; private set; }

        public FlexAttribute(int weight)
        {
            this.Weight = weight;
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class HideInDatabaseAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class EntriesAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class FKAttribute : PropertyAttribute
    {
        public readonly Type RepositoryType;
        public FKAttribute(Type entryType) => RepositoryType = entryType;
    }
}