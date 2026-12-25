using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ScrollUV : MonoBehaviour
{
    public float scrollSpeedY = 0.5f;

    private MeshRenderer meshRenderer;
    private Material materialInstance;

    void Start()
    {
        // 获取 MeshRenderer 并创建材质实例，防止修改项目中的原始材质
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            materialInstance = meshRenderer.material;
        }
    }

    void Update()
    {
        if (materialInstance == null) return;

        // 计算新的Y偏移量
        float newOffsetY = Time.time * scrollSpeedY;

        // 使用 _BaseMap (URP Unlit) 或 _MainTex (Standard)
        // 你可以通过 materialInstance.SetTextureOffset("_TextureName", ...) 来指定
        materialInstance.SetTextureOffset("_BaseMap", new Vector2(0, newOffsetY));
    }

    // 当物体销毁时，清理创建的材质实例
    void OnDestroy()
    {
        if (materialInstance != null)
        {
            Destroy(materialInstance);
        }
    }
}
    