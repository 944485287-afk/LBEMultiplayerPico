using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerNetMono : NetworkBehaviour
{
    public GameObject LeftHand;
    public GameObject RightHand;
    public GameObject Head; // 头部模型（用于远程玩家显示）


    private PlayerMono playerMono;
    private void Start()
    {
        if (IsOwner)
        {
            // 本地玩家：获取 PlayerMono 引用
            var player = GameObject.Find("XRPlayer");
            if (player != null)
            {
                playerMono = player.GetComponent<PlayerMono>();
            }
            
            // 隐藏本地玩家的网络模型（避免重复显示）
            SetModelVisible(false);
        }
        else
        {
            return;
        }
    }

    private void LateUpdate()
    {
        if (IsOwner)
        {
            // 本地玩家：上传位置数据到网络
            if (playerMono != null)
            {
                Head.transform.position = playerMono.Head.transform.position;
                Head.transform.rotation = playerMono.Head.transform.rotation;
                LeftHand.transform.position = playerMono.LeftHand.transform.position;
                LeftHand.transform.rotation = playerMono.LeftHand.transform.rotation;
                RightHand.transform.position = playerMono.RightHand.transform.position;
                RightHand.transform.rotation = playerMono.RightHand.transform.rotation;
            }
        }
    }

    void Update()
    {

    }


    /// <summary>
    /// 设置模型是否可见
    /// </summary>
    private void SetModelVisible(bool visible)
    {
        // 隐藏/显示所有渲染器
        foreach (var renderer in GetComponentsInChildren<MeshRenderer>())
        {
            renderer.enabled = visible;
        }
        foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            renderer.enabled = visible;
        }

        // 禁用/启用碰撞器（避免和本地AutoHand冲突）
        foreach (var collider in GetComponentsInChildren<Collider>())
        {
            collider.enabled = visible;
        }
    }
}
