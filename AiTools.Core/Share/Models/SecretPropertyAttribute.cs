namespace AiTools.Core.Share.Models;

/// <summary>
/// 機密情報プロパティ識別用の属性（通常のJSONシリアライズでは自動的に除外される）
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SecretPropertyAttribute : Attribute;
