using Interfaces;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Net.Http.Json;
using rfid_;


namespace _125GateAppWPF
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient http = new HttpClient()
        {
            BaseAddress = new Uri("")
        };

        public MainWindow()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            InitializeComponent();
            InitCom();
        }

        private void ShowPanel(StackPanel panel)
        {
            infoPanel.Visibility = Visibility.Collapsed;
            rechargePanel.Visibility = Visibility.Collapsed;
            lossPanel.Visibility = Visibility.Collapsed;
            portPanel.Visibility = Visibility.Collapsed;
            payPanel.Visibility = Visibility.Collapsed;
            panel.Visibility = Visibility.Visible;
        }

        // 左侧功能按钮事件
        private void btnInfo_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(infoPanel);
        }

        private void btnRecharge_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(rechargePanel);
        }

        private void btnLoss_Click(object sender, RoutedEventArgs e)
        {
            Dispatcher.Invoke(async () =>
            {
                string cardNumber = "";
                txtCardNumber.Text = "";
                txtRechargeCard.Text = "";
                txtLossCard.Text = "";
                txtBan.Text = "";
                txtName.Text = "";
                txtRechargeAmount.Text = "";
                txtStatu.Text = "";
                txtStudentID.Text = "";
            });
        }

        private void InitCom()
        {
            try
            {
                var o = ComHelper.Readjson();
                string portName = o["COM"].ToString();
                txtCom.Text = portName;
                int baud = int.Parse(o["BAUD"].ToString());

                if (ComHelper.openPort(portName, baud))
                {
                    lblComStatus.Text = portName;
                    lblComStatus.Foreground = System.Windows.Media.Brushes.Green;
                    ComHelper.sp.DataReceived += Sp_DataReceived;
                }
                else
                {
                    lblComStatus.Text = portName;
                    lblComStatus.Foreground = System.Windows.Media.Brushes.Red;
                }
            }
            catch
            {
                lblComStatus.Text = "连接异常";
                lblComStatus.Foreground = System.Windows.Media.Brushes.Red;
            }
        }

        private void Sp_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                Thread.Sleep(50);
                int len = ComHelper.sp.BytesToRead;
                if (len > 0)
                {
                    byte[] recbuf = new byte[len];
                    ComHelper.sp.Read(recbuf, 0, len);

                    List<byte[]> list = Protocol.bytesHandle(recbuf, len);
                    foreach (byte[] buf in list)
                    {
                        ProtocolModel p = Protocol.byteToProtocolModel(buf, buf.Length);
                        if (p != null &&
                            p.OrderCode[0] == Protocol.SingleCard_ACK[0] &&
                            p.OrderCode[1] == Protocol.SingleCard_ACK[1])
                        {
                            ShowCardNumber(p);
                        }
                    }
                }
            }
            catch { }
        }

        private void ShowCardNumber(ProtocolModel p)
        {
            Dispatcher.Invoke(async () =>
            {
                string cardNumber = Protocol.BytesToString(p.Content);
                txtCardNumber.Text = cardNumber;
                txtRechargeCard.Text=cardNumber;   
                txtLossCard.Text=cardNumber;

                await LoadStudentInfo(cardNumber);
            });
        }

        private async Task LoadStudentInfo(string card)
        {
            try
            {
                var data = new
                {
                    card_id = card,
                };
                var res = await http.PostAsJsonAsync("/api/card/query",data);
                var result = await res.Content.ReadFromJsonAsync<StudentInfoResponse>();
                if (result != null && result.code == 0)
                {
                    txtCardNumber.Text=card;
                    txtName.Text = result.data.name;
                    txtBan.Text = result.data.balance;
                    txtStudentID.Text = result.data.student_no;
                    txtStatu.Text = !result.data.statu ? "正常" : "挂失";
                }
                else if (result != null && result.code == 1)
                {
                    System.Windows.MessageBox.Show("信息获取失败："+result.msg);
                }else
                {
                    System.Windows.MessageBox.Show("未找到该会员");
                }
            }
            catch
            {
                System.Windows.MessageBox.Show("无法连接服务器");
            }
        }
        class StudentData 
        {
            public string card { get; set; }
            public string name { get; set; }
            public string banlance { get; set; }
            public string student_no { get; set; }
            public string balance { get; set; }
            public bool statu { get; set; }
        }
        class StudentInfoResponse
        {
            public int code { get; set; }
            public StudentData data { get; set; }
            public string msg {  get; set; }
        }


        private void btnReadCard_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Random r = new Random();
                byte comType = ConsumeType.getType(ConsumeType.RS485, ConsumeType.WIRED);
                byte order = Protocol.getOrder(true, false, false, 2, false);
                byte[] local = new byte[4];
                byte[] target = { 0x00, 0x00, 0x03, 0x01 };
                byte[] content = { 0x00 };
                byte[] buf = Protocol.sendMsg(comType, order, (byte)r.Next(100), local, target, Protocol.SingleCard_REQ, content);

                ComHelper.sp.Write(buf, 0, buf.Length);
            }
            catch
            {
                System.Windows.MessageBox.Show("未连接到读卡器。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnPort_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(portPanel);
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var o = ComHelper.Readjson();
                string portName = txtCom.Text;
                int baud = int.Parse(o["BAUD"].ToString());

                if (ComHelper.openPort(portName, baud))
                {
                    lblComStatus.Text = portName;
                    lblComStatus.Foreground = System.Windows.Media.Brushes.Green;
                    System.Windows.MessageBox.Show("设置成功，已连接到新端口！");
                    ComHelper.sp.DataReceived += Sp_DataReceived;
                }
                else
                {
                    lblComStatus.Text = portName;
                    lblComStatus.Foreground = System.Windows.Media.Brushes.Red;
                    System.Windows.MessageBox.Show("设置成功，但是没有连接到你设置的端口！");
                }
            }
            catch
            {
                lblComStatus.Text = "连接异常";
                lblComStatus.Foreground = System.Windows.Media.Brushes.Red;
                System.Windows.MessageBox.Show("设置成功，但是连接异常！");
            }
        }

        private string lastPayUrl = "";

        private async void Button_Click_1(object sender, RoutedEventArgs e)
        {
            string card = txtRechargeCard.Text;
            string amount = txtRechargeAmount.Text;

            if (string.IsNullOrWhiteSpace(card) || string.IsNullOrWhiteSpace(amount))
            {
                System.Windows.MessageBox.Show("请填写卡号和金额");
                return;
            }

            var data = new
            {
                card_id = card,
                amount = decimal.Parse(amount)
            };

            try
            {
                var res = await http.PostAsJsonAsync("/api/card/recharge", data);
                var result = await res.Content.ReadFromJsonAsync<RechargeResponse>();

                if (result.code == 0)
                {
                    lastPayUrl = result.pay_url;
                    //System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    //{
                    //    FileName = lastPayUrl,
                    //    UseShellExecute = true
                    //});
                    ShowPanel(payPanel);
                    Payment win = new Payment(lastPayUrl);
                    win.Owner = this;
                    win.ShowDialog();
                    
                }
                else
                {
                    System.Windows.MessageBox.Show("充值失败：" + result.msg);
                }
            }
            catch
            {
                System.Windows.MessageBox.Show("服务器连接失败");
            }
        }


        class RechargeResponse
        {
            public int code { get; set; }
            public string pay_url { get; set; }
            public string msg { get; set; }
        }

        private void BtnReopenPay_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(lastPayUrl))
            {
                //System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                //{
                //    FileName = lastPayUrl,
                //    UseShellExecute = true
                //});
                Payment win = new Payment(lastPayUrl);
                win.Owner = this; 
                win.ShowDialog();
            }
        }

        private async void BtnPayDone_Click(object sender, RoutedEventArgs e)
        {
            ShowPanel(infoPanel);
            await LoadStudentInfo(txtRechargeCard.Text);
        }


    }
}
