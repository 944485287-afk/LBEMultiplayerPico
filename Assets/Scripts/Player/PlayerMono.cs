using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMono : MonoBehaviour
{
    public GameObject Head;
    public GameObject LeftHand;
    public GameObject RightHand;



    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.A))
        {
            //WeaponManager.Instance.CreateWeapon(20100, new Vector3(2,1,1), Quaternion.identity);
        }
        if (Input.GetKeyDown(KeyCode.Z))
        {
            //WeaponManager.Instance.CreateWeapon(10100, new Vector3(-2, 1, 1), Quaternion.identity);
        }
        

        if (Input.GetKeyDown(KeyCode.S))
        {
            //WeaponManager.Instance.DestroyAllWeapons();
        }
    }
}
