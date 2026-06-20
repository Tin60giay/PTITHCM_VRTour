using System;

// Bắt buộc phải có [Serializable] thì Unity mới hiểu để chuyển đổi dữ liệu từ chuỗi JSON sang C# được
[Serializable]
public class User
{
    public string User_Id;
    public string User_Name;
    public string User_Phone;
    public string User_Hometown;
    public string User_School;
    public string Device_Info;
    public string User_URL;
}

[Serializable]
public class UserAccount
{
    public string Account_Id;
    public string User_Id;
    public string User_Username;
}

[Serializable]
public class LoginSession
{
    public string Login_Id;
    public string User_Id;
    public DateTime Session_Join_Time;
}