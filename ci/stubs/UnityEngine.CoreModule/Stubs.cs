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
    }

    public static class Time
    {
        public static int frameCount => 0;

        public static float realtimeSinceStartup => 0f;
    }
}
