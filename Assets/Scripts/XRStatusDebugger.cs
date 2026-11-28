
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

public class XRStatusDebugger : MonoBehaviour
{
    private IEnumerator Start()
    {
        // 等待 XR 初始化完成
        yield return new WaitForSecondsRealtime(3f);

        CheckXR();
    }

    private void CheckXR()
    {
        Debug.Log("========== XR CHECK ==========");

        var settings = XRGeneralSettings.Instance;

        if (settings == null || settings.Manager == null)
        {
            Debug.LogError("[XR] XR Manager 不存在");
            return;
        }

        var manager = settings.Manager;

        Debug.Log(
            "[XR] Initialized: " +
            manager.isInitializationComplete
        );

        Debug.Log(
            "[XR] Active Loader: " +
            (manager.activeLoader != null
                ? manager.activeLoader.name
                : "NULL")
        );

        var displays = new List<XRDisplaySubsystem>();

        SubsystemManager.GetSubsystems(displays);

        Debug.Log("[XR] Display Count: " + displays.Count);

        foreach (var display in displays)
        {
            Debug.Log(
                "[XR] Display Running: " + display.running
            );
        }

        var inputs = new List<XRInputSubsystem>();

        SubsystemManager.GetSubsystems(inputs);

        Debug.Log("[XR] Input Count: " + inputs.Count);

        foreach (var input in inputs)
        {
            Debug.Log(
                "[XR] Input Running: " + input.running
            );
        }

        Debug.Log("========== XR CHECK END ==========");
    }
}
