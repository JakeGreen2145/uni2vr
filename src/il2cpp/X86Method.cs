using System;

namespace GUVR
{
    // Only runtime_invoke has a known call shape here. Never call a generated method
    // pointer, a stripped method's icall, or an injected variant on x86.
    sealed unsafe class X86Method
    {
        readonly IntPtr method, owner, valueClass;
        readonly Kind kind;
        readonly bool setter, isStatic;
        readonly int bytes;

        X86Method(IntPtr method, IntPtr owner, IntPtr valueClass, Kind kind, int bytes, bool setter, bool isStatic)
        {
            this.method = method;
            this.owner = owner;
            this.valueClass = valueClass;
            this.kind = kind;
            this.bytes = bytes;
            this.setter = setter;
            this.isStatic = isStatic;
        }

        // Il2CppTypeEnum. A matched class alone does not establish a by-value signature.
        static int TypeCode(Kind kind)
        {
            switch (kind)
            {
                case Kind.Bool: return 2;
                case Kind.Int: return 8;
                case Kind.Float: return 12;
                case Kind.Vector3: case Kind.Quaternion: case Kind.Matrix: return 17;
                case Kind.Object: return 18;
                case Kind.Pointer: return 24;
                default: throw new NotSupportedException();
            }
        }

        public static X86Method Find(string type, string name, int argc)
        {
            string fullName;
            Kind kind;
            int bytes;
            bool isStatic = false;
            switch (type + "." + name)
            {
                case "Camera.get_main":
                    isStatic = true; fullName = "UnityEngine.Camera"; kind = Kind.Object; bytes = 0; break;
                case "Component.get_transform":
                    fullName = "UnityEngine.Transform"; kind = Kind.Object; bytes = 0; break;
                case "Camera.get_targetTexture": case "Camera.set_targetTexture":
                    fullName = "UnityEngine.RenderTexture"; kind = Kind.Object; bytes = 0; break;
                case "Camera.get_fieldOfView": case "Camera.set_fieldOfView":
                    fullName = "System.Single"; kind = Kind.Float; bytes = 4; break;
                case "Camera.get_orthographic": case "Camera.set_orthographic":
                    fullName = "System.Boolean"; kind = Kind.Bool; bytes = 1; break;
                case "Camera.get_cullingMask": case "Camera.set_cullingMask":
                    fullName = "System.Int32"; kind = Kind.Int; bytes = 4; break;
                case "Camera.get_projectionMatrix": case "Camera.set_projectionMatrix":
                    fullName = "UnityEngine.Matrix4x4"; kind = Kind.Matrix; bytes = 64; break;
                case "Transform.get_position": case "Transform.set_position":
                    fullName = "UnityEngine.Vector3"; kind = Kind.Vector3; bytes = 12; break;
                case "Transform.get_rotation": case "Transform.set_rotation":
                    fullName = "UnityEngine.Quaternion"; kind = Kind.Quaternion; bytes = 16; break;
                case "Texture.GetNativeTexturePtr":
                    fullName = "System.IntPtr"; kind = Kind.Pointer; bytes = IntPtr.Size; break;
                default: return null;
            }

            bool setter = name.StartsWith("set_", StringComparison.Ordinal);
            if (IntPtr.Size != 4 || argc != (setter ? 1 : 0)) return null;
            IntPtr owner = Il.Class("UnityEngine." + type), value = Il.Class(fullName);
            if (owner == IntPtr.Zero || value == IntPtr.Zero || Il.il2cpp_class_is_valuetype(value) != (bytes != 0)) return null;
            if (Il.il2cpp_class_is_valuetype(owner) || (bytes != 0 && Il.il2cpp_class_value_size(value, IntPtr.Zero) != bytes)) return null;

            IntPtr it = IntPtr.Zero, match = IntPtr.Zero, m;
            while ((m = Il.il2cpp_class_get_methods(owner, ref it)) != IntPtr.Zero)
            {
                if (Il.Utf(Il.il2cpp_method_get_name(m)) != name || Il.il2cpp_method_get_param_count(m) != argc ||
                    Il.il2cpp_method_is_generic(m) || ((Il.il2cpp_method_get_flags(m, IntPtr.Zero) & 0x10) != 0) != isStatic) continue;
                IntPtr t = Il.il2cpp_method_get_return_type(m);
                if (t == IntPtr.Zero || Il.il2cpp_type_is_byref(t)) continue;
                if (setter)
                {
                    if (Il.il2cpp_type_get_type(t) != 1) continue; // IL2CPP_TYPE_VOID
                    t = Il.il2cpp_method_get_param(m, 0);
                    if (t == IntPtr.Zero || Il.il2cpp_type_is_byref(t)) continue;
                }
                if (Il.il2cpp_type_get_type(t) != TypeCode(kind) || Il.il2cpp_class_from_type(t) != value) continue;
                if (match != IntPtr.Zero) return null;
                match = m;
            }
            if (match == IntPtr.Zero) return null;
            Il.il2cpp_runtime_class_init(owner);
            return new X86Method(match, owner, value, kind, bytes, setter, isStatic);
        }

        static bool Instance(IntPtr obj, IntPtr expected)
        {
            return obj != IntPtr.Zero && Il.il2cpp_class_is_assignable_from(expected, Il.il2cpp_object_get_class(obj));
        }

        public ulong Call(IntPtr self, Kind result, void* to, int size, A* args, int count)
        {
            if ((isStatic ? self != IntPtr.Zero : !Instance(self, owner)) ||
                count != (setter ? 1 : 0) || result != (setter ? Kind.Void : kind))
                throw new GameException("x86 method signature mismatch");

            // runtime_invoke takes object arguments directly and value arguments by address.
            if (setter)
            {
                if (args->k != kind) throw new GameException("x86 argument type mismatch");
                void* arg;
                if (kind == Kind.Object)
                {
                    arg = (void*)args->v;
                    if (arg != null && !Instance((IntPtr)arg, valueClass)) throw new GameException("x86 object type mismatch");
                }
                else if (bytes > 4)
                {
                    arg = (void*)args->v;
                    if (arg == null) throw new GameException("missing x86 value");
                }
                else arg = &args->v;
                if (Il.Invoke(method, self, &arg) != IntPtr.Zero) throw new GameException("unexpected x86 setter result");
                return 0;
            }

            if (bytes > 4 && (to == null || size != bytes)) throw new GameException("x86 result buffer mismatch");
            IntPtr box = Il.Invoke(method, self, null);
            if (kind == Kind.Object)
            {
                if (box != IntPtr.Zero && !Instance(box, valueClass)) throw new GameException("x86 reference result mismatch");
                return (ulong)(void*)box;
            }
            if (box == IntPtr.Zero || Il.il2cpp_object_get_class(box) != valueClass)
                throw new GameException("x86 boxed result mismatch");
            void* data = (void*)Il.il2cpp_object_unbox(box);
            if (data == null) throw new GameException("missing x86 boxed value");
            if (bytes == 1) return *(byte*)data;
            if (bytes == 4) return *(uint*)data;
            Buffer.MemoryCopy(data, to, size, bytes);
            return 0;
        }
    }
}
