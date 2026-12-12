using System.Collections.Generic;
using UnityEngine;
namespace SunpressWinery
{
    public sealed class WinePallet : MonoBehaviour
    {
        internal readonly List<WineCase> cases=new(10);
        internal bool onTruck;
    }
}
