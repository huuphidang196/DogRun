using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DogStateAbstract : DogCtrlAbstract
{
    /// <summary>
    /// Con này có động tác riêng dành cho đúng lúc này không (khai báo trong SO, và Animator phải có clip Special).
    /// </summary>
    protected virtual bool HasSpecial(DogSpecialMoment moment)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        return config != null &&
               config.SpecialMoment == moment &&
               config.SpecialTime > 0f &&
               this.DogObjCtrl.DogModel.HasSpecialClip;
    }
}
