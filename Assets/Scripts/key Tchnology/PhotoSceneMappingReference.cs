using UnityEngine;

/// <summary>
/// 放在照片物件上，指定這張照片使用哪一份 PhotoSceneMapping。
/// </summary>
[DisallowMultipleComponent]
public class PhotoSceneMappingReference : MonoBehaviour
{
    [Header("這張照片使用的透視設定")]
    [SerializeField] private PhotoSceneMapping mapping;

    public PhotoSceneMapping Mapping => mapping;

    public bool TryGetMapping(out PhotoSceneMapping result)
    {
        result = mapping;

        if (result == null)
        {
            Debug.LogError(
                $"照片 {name} 尚未指定 PhotoSceneMapping。",
                this
            );
            return false;
        }

        if (!result.TryValidate(out string errorMessage))
        {
            Debug.LogError(
                $"照片 {name} 的 PhotoSceneMapping 設定錯誤：{errorMessage}",
                this
            );
            return false;
        }

        return true;
    }
}
