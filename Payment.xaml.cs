using System;
using System.Windows;

namespace rfid_
{
    public partial class Payment : Window
    {
        public Payment(string url)
        {
            InitializeComponent();

            Loaded += async (s, e) =>
            {
                await wv.EnsureCoreWebView2Async();
                wv.CoreWebView2.NavigationCompleted += OnNavigationCompleted;
                wv.CoreWebView2.NavigationStarting += OnNavigationStarting;
                wv.Source = new Uri(url);
            };
        }

        // 页面开始加载 → 显示遮罩
        private void OnNavigationStarting(object sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs e)
        {
            LoadingMask.Visibility = Visibility.Visible;
        }

        // 页面加载完成 → 隐藏遮罩 & 注入悬浮刷新按钮 & 检查跳转关闭
        private async void OnNavigationCompleted(object sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
        {
            // 隐藏遮罩
            LoadingMask.Visibility = Visibility.Collapsed;

            // 如果跳转到 rfid，关闭窗口
            string url = wv.Source?.ToString() ?? "";
            if (url.StartsWith("http://rfid", StringComparison.OrdinalIgnoreCase))
            {
                this.Close();
                return;
            }

            // 注入悬浮按钮（防止跳转后丢失）
            string injectJs = @"
                (function() {
                    if (document.getElementById('floating-refresh-btn')) return;
                    
                    var btn = document.createElement('div');
                    btn.id = 'floating-refresh-btn';
                    btn.style.position = 'fixed';
                    btn.style.bottom = '20px';
                    btn.style.right = '20px';
                    btn.style.width = '60px';
                    btn.style.height = '60px';
                    btn.style.background = '#2E8BFF';
                    btn.style.color = '#fff';
                    btn.style.display = 'flex';
                    btn.style.alignItems = 'center';
                    btn.style.justifyContent = 'center';
                    btn.style.borderRadius = '50%';
                    btn.style.zIndex = '999999';
                    btn.style.cursor = 'pointer';
                    btn.style.boxShadow = '0 4px 10px rgba(0,0,0,0.3)';
                    btn.style.fontSize = '28px';
                    btn.innerText = '↻';

                    btn.onclick = function() {
                        location.reload();
                    };

                    document.body.appendChild(btn);
                })();
            ";
            try
            {
                await wv.CoreWebView2.ExecuteScriptAsync(injectJs);
            }
            catch { }
        }
    }
}
