using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DogCtrlAbstract : ObjCtrlAbstract
{
    public DogObjCtrl DogObjCtrl => this._ObjCtrl as DogObjCtrl;

    // Object con chép từ con chó khác sang vẫn giữ tham chiếu cũ (DogStuckDetector của cả đàn từng cùng trỏ vào Dog_Alarm,
    // nên các con khác kẹt mà không biết). Tham chiếu không phải con chó đang mang mình thì lấy lại cho đúng.
    protected override void LoadObjCtrl()
    {
        if (this._ObjCtrl != null && this.transform.IsChildOf(this._ObjCtrl.transform)) return;

        this._ObjCtrl = GetComponentInParent<ObjCtrl>(true);
    }
}
