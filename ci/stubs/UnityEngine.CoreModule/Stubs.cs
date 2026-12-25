using System;
using Il2CppInterop.Runtime.InteropTypes;

namespace UnityEngine
{
    public class Object : Il2CppObjectBase
    {
        public Object(IntPtr pointer) : base(pointer)
        {
        }

        public static bool operator ==(Object left, Object right) => ReferenceEquals(left, right);

        public static bool operator !=(Object left, Object right) => !ReferenceEquals(left, right);

        public override bool Equals(object obj) => ReferenceEquals(this, obj);

        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    public static class Time
    {
        public static int frameCount => 0;

        public static float realtimeSinceStartup => 0f;
    }
}
