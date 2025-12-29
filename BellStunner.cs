using System;
using System.Linq;
using UnityEngine;

namespace RevoltAndDevotion;

public class BellStunner : MonoBehaviour
{
    private bool deflected;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!RevoltAndDevotionPlugin.foundWidowControl || !RevoltAndDevotionPlugin.foundSinnerControl) return;
        if (RevoltAndDevotionPlugin.sinnerControl.ActiveStateName is "Death Stagger F" or "Death Stagger End" or "Set P2 Start") return;
        if (collision.gameObject.name.Contains("Slash")) deflected = true;
        if (RevoltAndDevotionPlugin.sinnerControl != null && collision.gameObject == RevoltAndDevotionPlugin.sinnerControl.gameObject && deflected)
        {
            RevoltAndDevotionPlugin.sinnerControl.SetState("Bind Break");
            RevoltAndDevotionPlugin.sinnerControl.gameObject.GetComponent<HealthManager>().hp -= 30;
            deflected = false;
        }
    }
    private void OnEnable() => deflected = false;
}