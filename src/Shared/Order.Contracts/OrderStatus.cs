namespace Order.Contracts;

public enum OrderStatus
{
    Pending,  //Mới đặt, chờ bếp nhận
    Preparing, // Bếp đnag chế biến
    Ready, //Món đã sẵn sàng
    Cancelled, //Huyr món
}