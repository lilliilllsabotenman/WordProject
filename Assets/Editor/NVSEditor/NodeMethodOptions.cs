// Editor/NodeMethodOptions.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace NVSEditor
{
    public class MethodParamInfo
    {
        public string Name;
        public Type Type;

        // 入力欄に出す表示名。[Label]が付いていればその文字列、無ければ引数名。
        // ポート名(配線の保存に使う識別子)はNameのままで、これは表示にだけ使う。
        public string Label;

        // 引数の既定値(C#の省略可能引数)。無ければnull。ノードを新しく置いたときの入力欄の初期値になる。
        public object DefaultValue;

        // [DialogueCsv]が付いた引数なら、入力欄の下に会話のプレビューを出す。
        public bool ShowDialoguePreview;

        // [ParamRange]が付いた引数なら、入力欄をスライダーにする。
        public bool HasRange;
        public float RangeMin;
        public float RangeMax;
    }

    public static class NodeMethodOptions
    {
        public static List<string> GetActionNames(Type sourceType)
        {
            return GetMethodNames(sourceType, typeof(VisualScriptingActionAttribute));
        }

        public static List<string> GetGetterNames(Type sourceType)
        {
            return GetMethodNames(sourceType, typeof(VisualScriptingGetter));
        }

        public static List<string> GetConditionNames(Type sourceType)
        {
            return GetMethodNames(sourceType, typeof(VisualScriptingConditionAttribute));
        }

        // 右クリックメニューに出すメソッド名の一覧。sourceTypeのHideNodeCategoriesで隠したカテゴリは除く。
        private static List<string> GetMethodNames(Type sourceType, Type attributeType)
        {
            if (sourceType == null) return new List<string>();

            string[] hidden = sourceType.GetCustomAttribute<HideNodeCategoriesAttribute>(inherit: true)?.Categories
                              ?? Array.Empty<string>();

            return sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.GetCustomAttribute(attributeType) != null)
                .Where(m => !hidden.Contains(GetCategory(m)))
                .Select(m => m.Name)
                .ToList();
        }

        // メソッドに付いた属性のCategory。未指定ならnull。
        private static string GetCategory(MethodInfo method)
        {
            string category =
                method.GetCustomAttribute<VisualScriptingActionAttribute>()?.Category
                ?? method.GetCustomAttribute<VisualScriptingConditionAttribute>()?.Category
                ?? method.GetCustomAttribute<VisualScriptingGetter>()?.Category;
            return string.IsNullOrEmpty(category) ? null : category;
        }

        // 右クリックメニューのカテゴリ名。属性で未指定ならfallback(ノード種別ごとの既定名)を返す。
        public static string GetCategory(Type sourceType, string methodName, string fallback)
        {
            MethodInfo method = sourceType?
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);
            return (method != null ? GetCategory(method) : null) ?? fallback;
        }

        public static List<MethodParamInfo> GetMethodParams(Type sourceType, string methodName)
        {
            if (sourceType == null) return new List<MethodParamInfo>();

            MethodInfo method = sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);

            if (method == null) return new List<MethodParamInfo>();

            return method.GetParameters()
                .Select(ToParamInfo)
                .ToList();
        }

        private static MethodParamInfo ToParamInfo(ParameterInfo p)
        {
            ParamRangeAttribute range = p.GetCustomAttribute<ParamRangeAttribute>();
            string label = p.GetCustomAttribute<LabelAttribute>()?.text;
            return new MethodParamInfo
            {
                Name = p.Name,
                Type = p.ParameterType,
                Label = string.IsNullOrEmpty(label) ? p.Name : label,
                DefaultValue = p.HasDefaultValue ? p.DefaultValue : null,
                ShowDialoguePreview = p.GetCustomAttribute<DialogueCsvAttribute>() != null,
                HasRange = range != null,
                RangeMin = range != null ? range.Min : 0f,
                RangeMax = range != null ? range.Max : 0f
            };
        }

        public static Type GetReturnType(Type sourceType, string methodName)
        {
            if (sourceType == null) return null;

            MethodInfo method = sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);

            return UnwrapTask(method?.ReturnType);
        }

        // 実行側(NodeExecutor)はTaskを待ってから結果を取り出すため、ポートの型もそれに合わせる。
        // Task → void(出力ポートなし)、Task<T> → T。
        private static Type UnwrapTask(Type returnType)
        {
            if (returnType == null) return null;
            if (returnType == typeof(System.Threading.Tasks.Task)) return typeof(void);
            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(System.Threading.Tasks.Task<>))
            {
                return returnType.GetGenericArguments()[0];
            }
            return returnType;
        }

        public static bool IsGetter(Type sourceType, string methodName)
        {
            if (sourceType == null) return false;

            MethodInfo method = sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);

            return method != null && method.GetCustomAttribute(typeof(VisualScriptingGetter)) != null;
        }

        // GetterのDisplayNameが設定されていればそれを、無ければメソッド名そのものを返す。
        public static string GetDisplayName(Type sourceType, string methodName)
        {
            if (sourceType == null) return methodName;

            MethodInfo method = sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);

            string displayName = method?.GetCustomAttribute<VisualScriptingGetter>()?.DisplayName;
            return string.IsNullOrEmpty(displayName) ? methodName : displayName;
        }

        // ActionのDisplayNameが設定されていればそれを、無ければメソッド名そのものを返す。
        public static string GetActionDisplayName(Type sourceType, string methodName)
        {
            if (sourceType == null) return methodName;

            MethodInfo method = sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);

            string displayName = method?.GetCustomAttribute<VisualScriptingActionAttribute>()?.DisplayName;
            return string.IsNullOrEmpty(displayName) ? methodName : displayName;
        }

        // ConditionのDisplayNameが設定されていればそれを、無ければメソッド名そのものを返す。
        public static string GetConditionDisplayName(Type sourceType, string methodName)
        {
            if (sourceType == null) return methodName;

            MethodInfo method = sourceType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == methodName);

            string displayName = method?.GetCustomAttribute<VisualScriptingConditionAttribute>()?.DisplayName;
            return string.IsNullOrEmpty(displayName) ? methodName : displayName;
        }
    }
}
