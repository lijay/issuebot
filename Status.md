# status 
- Status::1-UNCONFIRMED # 新開好的 issue 會被自動標記，並 assign 給負責的 leader
- Status::2-ASSIGNED    # issue 為 Status::1-UNCONFIRMED，且被 assign 給其他人時，自動更換為這個狀態
- Status::9-VERIFIED    # 當 RD 修正完成，指派了一個 Address:: 的 label 時，


# rd 處置時可以標的 label
- Address::NOT_A_BUG   # 由 rd 人員指定 bug 的處理方式1，被指定後會自動被 assigned 回開 bug 人員  
- Address::FIXED       # 由 rd 人員指定 bug 的處理方式1，被指定後會自動被 assigned 回開 bug 人員
- Address::DUPLICATE   # 由 rd 人員指定 bug 的處理方式2，被指定後會自動被 assigned 回開 bug 人員
- Address::WONTFIX     # 由 rd 人員指定 bug 的處理方式3，被指定後會自動被 assigned 回開 bug 人員

