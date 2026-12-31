using System.Net;
using System.Security.Cryptography;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace VoxInk;

[TestClass]
public sealed class RegressionTests
{
    [TestMethod]
    [DataRow("我用VoxInk听写", "我用 VoxInk 听写")]
    [DataRow("Agents. Md. Readme. dot md.", "AGENTS.md. README.md.")]
    [DataRow("Readme. Txt.", "README.txt.")]
    [DataRow("打开report_2。PDF和my-config. J S O N。", "打开 report_2.pdf 和 my-config.json。")]
    [DataRow("main 点 py、App。Xaml、demo dot xyzabc、data. dot CSV", "main.py、App.xaml、demo.xyzabc、data.csv")]
    [DataRow("Done. Next step. Keep MyFile.TXT and polkadot shirts.", "Done. Next step. Keep MyFile.TXT and polkadot shirts.")]
    [DataRow("修改agents 点 md和read me。dot M D。", "修改 AGENTS.md 和 README.md。")]
    [DataRow("agents.md、Readme.MD、agents dot md", "AGENTS.md、README.md、AGENTS.md")]
    [DataRow("`Agents. Md`、docs/readme.md、my-agents.md、readme.md.bak", "`Agents. Md`、docs/readme.md、my-agents.md、readme.md.bak")]
    [DataRow("iphone, mac book pro, chat gpt, open ai", "iPhone, MacBook Pro, ChatGPT, OpenAI")]
    [DataRow("使用iphone17promax或iPhone 18 Pro，ipad air", "使用 iPhone 17 Pro Max 或 iPhone 18 Pro，iPad Air")]
    [DataRow("macbookproM5max、AirPodspro、apple watch", "MacBook Pro M5 Max、AirPods Pro、Apple Watch")]
    [DataRow("Samsung GalaxyZFlip9、samsung，z fold８、GalaxyS26Ultra", "Samsung Galaxy Z Flip 9、Samsung Z Fold 8、Galaxy S26 Ultra")]
    [DataRow("NvidiaGeForceRTX5070ti、RTX5090、RX7900xtx", "NVIDIA GeForce RTX 5070 Ti、RTX 5090、RX 7900 XTX")]
    [DataRow("AMD Ryzen9 9950X、ryzen 7 9800 x3d、AMD7500f、7500F", "AMD Ryzen 9 9950X、Ryzen 7 9800X3D、AMD 7500F、7500F")]
    [DataRow("intel core i7 14700kf、Windows11Pro、Android16、ios18.2", "Intel Core i7-14700KF、Windows 11 Pro、Android 16、iOS 18.2")]
    [DataRow("gpt7.1astra, GPT 6.3, qwen3.5, 87.6MB", "GPT-7.1 Astra, GPT-6.3, Qwen3.5, 87.6 MB")]
    [DataRow("gpt4oMini、Pixel10proxl、RTX5080TiSuper、32GB", "GPT-4o Mini、Pixel 10 Pro XL、RTX 5080 Ti Super、32 GB")]
    [DataRow("I phone my friend. We are linked in a group. Windows11(x)", "I phone my friend. We are linked in a group. Windows11(x)")]
    [DataRow("pro max air fold, fooRTX5090, iphone17_case, RTX5090X, AB1234, 7500F", "pro max air fold, fooRTX5090, iphone17_case, RTX5090X, AB1234, 7500F")]
    [DataRow("rtx5090.exe, gpt6.3.txt, https://example.org/iphone17, openai@example.org, `iphone17`", "rtx5090.exe, gpt6.3.txt, https://example.org/iphone17, openai@example.org, `iphone17`")]
    [DataRow("中A文B中", "中 A 文 B 中")]
    [DataRow("GPT6.3Astra。Samsung，Z Fold8。", "GPT-6.3 Astra。Samsung Z Fold 8。")]
    [DataRow("使用GPT6.3 Astra，Samsung，平板。", "使用 GPT-6.3 Astra，Samsung，平板。")]
    [DataRow("试试GPT 6.3 Astra和Samsung,ZFold8吧", "试试 GPT-6.3 Astra 和 Samsung Z Fold 8 吧")]
    [DataRow("GPT6.3Astra.txt、https://example.org/GPT6.3Astra、`Samsung，Z Fold8`", "GPT6.3Astra.txt、https://example.org/GPT6.3Astra、`Samsung，Z Fold8`")]
    [DataRow("测试Qwen3模型，今天12点", "测试 Qwen3 模型，今天 12 点")]
    [DataRow("中文 English  保留\nHello，世界！", "中文 English 保留\nHello，世界！")]
    [DataRow("下载３.５GB需要10Gbps带宽", "下载 3.5 GB 需要 10 Gbps 带宽")]
    [DataRow("文件有87.6 兆 B这么大", "文件有 87.6 MB 这么大")]
    [DataRow("87.6兆B、100兆宽带、2兆 bit、3兆 Bytes", "87.6 MB、100 兆宽带、2 兆 bit、3 兆 Bytes")]
    [DataRow("共5000元，增幅15 %左右，角度90 °以上", "共 5000 元，增幅 15% 左右，角度 90° 以上")]
    [DataRow("温度-10℃，重20kg，时间12:30。", "温度 -10 ℃，重 20 kg，时间 12:30。")]
    [DataRow("你好 , 今天 (周一) 好吗??!!?!", "你好，今天（周一）好吗？！")]
    [DataRow("试用github和豆瓣FM吧!", "试用 GitHub 和豆瓣FM 吧！")]
    [DataRow("我说 \"你好\" 。", "我说“你好”。")]
    [DataRow("他说「Stay hungry, stay foolish.」", "他说「Stay hungry, stay foolish.」")]
    [DataRow("请看https://github.com/a?x=1&b=2和a@b.com。", "请看 https://github.com/a?x=1&b=2 和 a@b.com。")]
    [DataRow("运行`x=3GB`和foo(x)，写C++代码", "运行 `x=3GB` 和 foo(x)，写 C++ 代码")]
    [DataRow("今天1点\r\n```\n中文2个\n```\nA和B", "今天 1 点\r\n```\n中文2个\n```\nA 和 B")]
    [DataRow("版本v1.2.3可用，电脑有20TB。", "版本 v1.2.3 可用，电脑有 20 TB。")]
    [DataRow("Hello, world! It's 10:30.", "Hello, world! It's 10:30.")]
    [DataRow("她说「Hello，world！」", "她说「Hello, world!」")]
    [DataRow("用.NET和C#开发", "用 .NET 和 C# 开发")]
    [DataRow("增长１２．５ ％，只有1.5kg重", "增长 12.5%，只有 1.5 kg 重")]
    [DataRow("支持[链接](https://example.org)和D:\\data\\file.txt。", "支持 [链接](https://example.org) 和 D:\\data\\file.txt。")]
    [DataRow("请用GitHub登录，别改github_user。", "请用 GitHub 登录，别改 github_user。")]
    public void FormatsDictation(string input, string expected)
    {
        Assert.AreEqual(expected, DictationText.Format(input));
        Assert.AreEqual(expected, DictationText.Format(expected));
    }

    [TestMethod]
    [DataRow("二零一七。三点五点六。AK 四七。AMD 七五零零 F。门前有三十八棵树。",
        "2017。3.5.6。AK-47。AMD 7500F。门前有 38 棵树。")]
    [DataRow("AK四七、AK 四十七、AK-四七、AK-47", "AK-47、AK-47、AK-47、AK-47")]
    [DataRow("AK 47、AK47、ak 四七、AK470", "AK-47、AK-47、AK-47、AK470")]
    [DataRow("HK4 幺 6。", "HK416。")]
    [DataRow("我用iPhone十七ProMax和RTX五零九零。", "我用 iPhone 17 Pro Max 和 RTX 5090。")]
    [DataRow("Samsung，Z Fold八。Windows十一。GPT六点三Astra。", "Samsung Z Fold 8。Windows 11。GPT-6.3 Astra。")]
    [DataRow("文件有 87.6 兆 B 这么大。", "文件有 87.6 MB 这么大。")]
    [DataRow("三十几岁。十几个人。", "三十几岁。十几个人。")]
    [DataRow("前两天，两三个", "前两天，两三个")]
    [DataRow("前兩天。兩三個。等一两天，来三四个人。", "前兩天。兩三個。等一两天，来三四个人。")]
    [DataRow("两天，三个，二十三个，23 个。", "2 天，3 个，23 个，23 个。")]
    [DataRow("30 几岁。10 几个人。", "三十几岁。十几个人。")]
    [DataRow("他 30 几岁，有二十 几本书，来了几十个人。", "他三十几岁，有二十几本书，来了几十个人。")]
    [DataRow("四十幾歲、５０ 幾個人、一百二十几元、几百万元", "四十幾歲、五十幾個人、一百二十几元、几百万元")]
    [DataRow("三十岁，十个人，三十几乎是十的三倍。", "30 岁，10 个人，30 几乎是 10 的 3 倍。")]
    [DataRow("加 8613812345678。", "+8613812345678。")]
    [DataRow("加 八六 幺三八 一二三四 五六七八。", "+8613812345678。")]
    [DataRow("电话是加号 86 138 1234 5678。", "电话是 +8613812345678。")]
    [DataRow("＋８６ １３８１２３４５６７８", "+8613812345678")]
    [DataRow("添加 8613812345678，1 加 2，加 86。", "添加 8613812345678，1 + 2，加 86。")]
    [DataRow("一加一等于 2。9 除以 3 等于 3。一加一不等于 3。根号 2。5 分之 8。正负 8。6 大于 2。负 9。派加 e 等于几？",
        "1 + 1 = 2。9 ÷ 3 = 3。1 + 1 ≠ 3。√2。8/5。±8。6 > 2。-9。π + e = 几？")]
    [DataRow("三分之一加三分之二等于一。", "1/3 + 2/3 = 1。")]
    [DataRow("负三点五乘以二等于负七。", "-3.5 × 2 = -7。")]
    [DataRow("十二减去六大于等于五，六小于十。", "12 - 6 ≥ 5，6 < 10。")]
    [DataRow("根號二加正負三等於多少？", "√2 + ±3 = 多少？")]
    [DataRow("正負√2、正负根号二、正負 根號 二、± √ 2", "±√2、±√2、±√2、±√2")]
    [DataRow("二加正負√2等於多少？", "2 + ±√2 = 多少？")]
    [DataRow("负根号三，五减二。", "-√3，5 - 2。")]
    [DataRow("正负，x 的平方。", "±x²。")]
    [DataRow("a 的 x 次方。a 的 x + 6 次方。一的 8/5 次方。n 的 1/2 次方。3 的平方根。3 的立方根。派的 2 次方。",
        "aˣ。a^(x+6)。1^(8/5)。n^(1/2)。√3。∛3。π²。")]
    [DataRow("a的x加六次方，n的二分之一次方，十的负三次方。", "a^(x+6)，n^(1/2)，10⁻³。")]
    [DataRow("求a的x减六次方的值。", "求 a^(x-6) 的值。")]
    [DataRow("求n的1 / 2次方的值。", "求 n^(1/2) 的值。")]
    [DataRow("a的1/2次方加b的2/3次方", "a^(1/2) + b^(2/3)")]
    [DataRow("求a的x次方和b的y次方的值。", "求 aˣ 和 bʸ 的值。")]
    [DataRow("三的平方根加三的立方根等于几？", "√3 + ∛3 = 几？")]
    [DataRow("a的x次方加b的y次方", "aˣ + bʸ")]
    [DataRow("正負, X 的平方、正负x平方、± y 的立方", "±X²、±x²、±y³")]
    [DataRow("x 的平方加 y 的平方等于 z 的平方。", "x² + y² = z²。")]
    [DataRow("正负，先看符号。面积三十平方米。", "正负，先看符号。面积 30 平方米。")]
    [DataRow("一加手机，派人加班，负责任，参加活动。", "一加手机，派人加班，负责任，参加活动。")]
    [DataRow("加 86138123456789。", "加 86138123456789。")]
    [DataRow("HK 四幺六、HK4一6、HK ４ 幺 ６、HK 四一六", "HK416、HK416、HK416、HK416")]
    [DataRow("编号幺零幺，代号X9 幺 2。", "编号 101，代号 X912。")]
    [DataRow("老幺和幺妹，别闹幺蛾子。", "老幺和幺妹，别闹幺蛾子。")]
    [DataRow("用MP3 一起听，分组12 34。", "用 MP3 一起听，分组 12 34。")]
    [DataRow("三八妇女节、三八線、七七事变、三八线、三八婦女節、七七事變", "三八妇女节、三八線、七七事变、三八线、三八婦女節、七七事變")]
    [DataRow("三八妇女节有三十八人，七七事变发生于一九三七年。", "三八妇女节有 38 人，七七事变发生于 1937 年。")]
    [DataRow("编号零零七，三點一四，二〇二六年", "编号 007，3.14，2026 年")]
    [DataRow("3 点 1415926535897932384626433832795028841971。", "3.1415926535897932384626433832795028841971。")]
    [DataRow("三 点 1400、3點零五、0 点 00100、3 点 5 点 6", "3.1400、3.05、0.00100、3.5.6")]
    [DataRow("3 点 15 分出发，下午 4 點 05 分到。", "3:15 出发，下午 4:05 到。")]
    [DataRow("三点二十七。三点二七。三点二十七分。三点一四一五九。", "3:27。3.27。3:27。3.14159。")]
    [DataRow("上午九点半，下午两点一刻，晚上八点三刻。", "上午 9:30，下午 2:15，晚上 8:45。")]
    [DataRow("明天上午十点开会，下午 3 点 27 出发。", "明天上午 10:00 开会，下午 3:27 出发。")]
    [DataRow("零点零五分零九秒，二十三时五十九分五十九秒。", "0:05:09，23:59:59。")]
    [DataRow("三點二十七，三点整，下午三点。", "3:27，3:00，下午 3:00。")]
    [DataRow("三点。", "3:00。")]
    [DataRow("星期三三点半，周五十点钟，六点十分一起走。", "星期三 3:30，周五 10:00，6:10 一起走。")]
    [DataRow("多一点点，等十分钟。", "多一点点，等 10 分钟。")]
    [DataRow("3 点 27，三点五，三点五点六。", "3.27，3.5，3.5.6。")]
    [DataRow("负 3 点 14 加 2 点 50", "-3.14 + 2.50")]
    [DataRow("两千五。两千零五。兩千〇五。", "2500。2005。2005。")]
    [DataRow("一百二、三千四百五、三萬六、两亿五、二十五", "120、3450、36000、250000000、25")]
    [DataRow("两千零三十元，一万一千人，十二亿三千四百五十六万七千八百九十", "2030 元，11000 人，1234567890")]
    [DataRow("星期三一起去四川，三点五分出发。", "星期三一起去四川，3:05 出发。")]
    [DataRow("能不能统一一下？", "能不能统一一下？")]
    [DataRow("請統一一下，编号一一。", "請統一一下，编号 11。")]
    [DataRow("三心二意，七上八下，四面八方。", "三心二意，七上八下，四面八方。")]
    [DataRow("第 3 方。1 本正经。2 话不说。8 仙過海。GPT6.3Astra。Samsung，Z Fold8。",
        "第三方。一本正经。二话不说。八仙過海。GPT-6.3 Astra。Samsung Z Fold 8。")]
    [DataRow("第三方、一本正经、二话不说、八仙过海", "第三方、一本正经、二话不说、八仙过海")]
    [DataRow("3 花聚顶。3 陽開泰。5 福临门。", "三花聚顶。三陽開泰。五福临门。")]
    [DataRow("三花聚頂、三阳开泰、五福臨門、四季平安", "三花聚頂、三阳开泰、五福臨門、四季平安")]
    [DataRow("祝你 1 帆风顺、２ 龙戏珠、6 六大顺、7 上 8 下、10 全 10 美！", "祝你一帆风顺、二龙戏珠、六六大顺、七上八下、十全十美！")]
    [DataRow("他总是丢 3 落 4，做事 3 心 2 意。", "他总是丢三落四，做事三心二意。")]
    [DataRow("这叫 1 举 2 得。1 点 1 滴，100 发 100 中。", "这叫一举两得。一点一滴，百发百中。")]
    [DataRow("丢 3 落 4.5，版本V3花聚顶。", "丢 3 落 4.5，版本 V3 花聚顶。")]
    [DataRow("十三个人、三十三天、五本书、13 花聚顶、3.5 福临门、三点半", "13 个人、33 天、5 本书、13 花聚顶、3.5 福临门、3:30")]
    [DataRow("他 1 本正经地说，大家 2 话不说就走了。", "他一本正经地说，大家二话不说就走了。")]
    [DataRow("第３方、１本正經、２話不說、８仙過海", "第三方、一本正經、二話不說、八仙過海")]
    [DataRow("第三章有一本书，第二题有八个人。", "第 3 章有 1 本书，第 2 题有 8 个人。")]
    [DataRow("代码`二零一七`和三十八", "代码 `二零一七` 和 38")]
    public void ConvertsSpokenNumbers(string input, string expected)
    {
        Assert.AreEqual(expected, DictationText.Format(input, true, true));
        Assert.AreEqual(expected, DictationText.Format(expected, true, true));
    }

    [TestMethod]
    [DataRow("VoxInk.NumericIdioms.txt")]
    [DataRow("VoxInk.NumericPhrases.txt")]
    public void NumericExpressionsRoundTrip(string resource)
    {
        using var reader = new StreamReader(typeof(ChineseNumbers).Assembly
            .GetManifestResourceStream(resource)!);
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#')) continue;
            foreach (var word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                Assert.AreEqual(4, word.Length, word);
                Assert.AreEqual(word, ChineseNumbers.Convert(word));
                var spoken = string.Join(" ", word.Select(c =>
                {
                    int digit = "零一二三四五六七八九十".IndexOf(c);
                    return digit >= 0 ? digit.ToString() : c.ToString();
                }));
                Assert.AreEqual(word, ChineseNumbers.Convert(spoken), spoken);
            }
        }
    }

    [TestMethod]
    public void NumberConversionAndTypographyAreIndependent()
    {
        const string input = "有三十八棵树,用VoxInk";
        Assert.AreEqual(input, DictationText.Format(input, false, false));
        Assert.AreEqual("三点二十七。", DictationText.Format("三点二十七。", true, false));
        Assert.AreEqual("三点二十七。", DictationText.Format("三点二十七。", false, false));
        Assert.AreEqual("3:27。", DictationText.Format("三点二十七。", false, true));
        Assert.AreEqual("3.1400", DictationText.Format("3 点 1400", false, true));
        Assert.AreEqual("3 点 1400", DictationText.Format("3 点 1400", true, false));
        Assert.AreEqual("一加一等于 2。", DictationText.Format("一加一等于 2。", true, false));
        Assert.AreEqual("1 + 1 = 2。", DictationText.Format("一加一等于 2。", false, true));
        Assert.AreEqual("HK416。", DictationText.Format("HK4 幺 6。", false, true));
        Assert.AreEqual("iphone17promax", DictationText.Format("iphone17promax", false, false));
        Assert.AreEqual("iPhone 17 Pro Max", DictationText.Format("iphone十七promax", false, true));
        Assert.AreEqual("+8613812345678。", DictationText.Format("加 8613812345678。", false, true));
        Assert.AreEqual("加 8613812345678。", DictationText.Format("加 8613812345678。", true, false));
        Assert.AreEqual("HK4 幺 6。", DictationText.Format("HK4 幺 6。", true, false));
        Assert.AreEqual("有38棵树,用VoxInk", DictationText.Format(input, false, true));
        Assert.AreEqual("有三十八棵树，用 VoxInk", DictationText.Format(input, true, false));
        Assert.AreEqual("有 38 棵树，用 VoxInk", DictationText.Format(input, true, true));
    }

    [TestMethod]
    public void OptionDefaultsAndPersistence()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var options = new AppOptions(folder.FullName);
            Assert.IsTrue(options.ConvertNumbers);
            options.ConvertNumbers = false;
            Assert.IsTrue(options.ChineseTypography);
            options.ChineseTypography = false;
            Assert.IsFalse(options.InTray);
            Assert.IsTrue(options.LoadModel);
            options.LoadModel = false;
            options.InTray = true;
            var reopened = new AppOptions(folder.FullName);
            Assert.IsFalse(reopened.ConvertNumbers);
            reopened.ConvertNumbers = true;
            Assert.IsTrue(options.ConvertNumbers);
            Assert.IsFalse(reopened.ChineseTypography);
            reopened.ChineseTypography = true;
            Assert.IsTrue(options.ChineseTypography);
            Assert.IsTrue(reopened.InTray);
            Assert.IsFalse(reopened.LoadModel);
            reopened.LoadModel = true;
            reopened.InTray = false;
            Assert.IsTrue(options.LoadModel);
            Assert.IsFalse(options.InTray);
            options.LoadModel = false;
            Assert.IsFalse(reopened.LoadModel);
        }
        finally { folder.Delete(true); }
    }

    sealed class Reject(HttpStatusCode code) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            var response = new HttpResponseMessage(code);
            response.Headers.Location = new Uri("https://huggingface.co/file");
            return Task.FromResult(response);
        }
    }
    sealed class Fake : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Headers.UserAgent.ToString() != "VoxInk/1.0") throw new Exception("missing User-Agent");
            if (request.RequestUri!.Host == "modelscope.cn")
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://cdn-lfs-cn-1.modelscope.cn/test");
                return Task.FromResult(redirect);
            }
            if (request.RequestUri.Host != "cdn-lfs-cn-1.modelscope.cn") throw new Exception("unexpected host");
            if (request.Headers.Range?.Ranges.Single().From != 2) throw new Exception("range");
            var data = new ByteArrayContent([3, 4]);
            data.Headers.ContentRange = new(2, 3, 4);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = data });
        }
    }
    [TestMethod]
    public async Task CapsTapAndHold()
    {
        var tap = new CapsPress(100);
        Assert.IsTrue(tap.ReleaseAsTap(399));
        Assert.IsFalse(tap.ReleaseAsTap(400));
        await tap.WaitForDecision();
        Assert.IsFalse(tap.Dictating);

        var hold = new CapsPress(400);
        var delayedTap = new CapsPress(500);
        await Task.WhenAll(hold.WaitForDecision(), delayedTap.WaitForDecision());
        Assert.IsTrue(hold.Dictating);
        Assert.IsTrue(delayedTap.ReleaseAsTap(790));
        Assert.IsFalse(delayedTap.Dictating);
        Assert.IsFalse(hold.ReleaseAsTap(750));
        Assert.IsFalse(hold.Down);
        Assert.IsTrue(hold.Dictating);

        var releasedBeforeTimer = new CapsPress(800);
        Assert.IsFalse(releasedBeforeTimer.ReleaseAsTap(1100));
        await releasedBeforeTimer.WaitForDecision();
        Assert.IsTrue(releasedBeforeTimer.Dictating);

        var canceled = new CapsPress(1200);
        canceled.Cancel();
        Assert.IsFalse(canceled.ReleaseAsTap(1300));
        await canceled.WaitForDecision();
        Assert.IsFalse(canceled.Dictating);
    }

    [TestMethod]
    public void ShortcutAndAudio()
    {
        if (Shortcut.Parse("2,119").Label != "Ctrl + F8" || Shortcut.Parse("0,65") != Shortcut.Default ||
           Shortcut.Parse("0,20").Label != "CapsLock") throw new Exception("shortcut");
        if (Speech.Parse("language Chinese<asr_text>声墨") != "声墨") throw new Exception("parse");
        var wav = Recorder.ConvertAudio(new SignalGenerator(48000, 2).Take(TimeSpan.FromSeconds(1)));
        using var reader = new WaveFileReader(new MemoryStream(wav));
        if (reader.WaveFormat.SampleRate != 16000 || reader.WaveFormat.Channels != 1 || reader.WaveFormat.BitsPerSample != 16 || Math.Abs(reader.TotalTime.TotalSeconds - 1) > .02) throw new Exception("audio");
    }

    [TestMethod]
    public async Task StorageAndDownload()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            int calls = 0;
            bool Notify() { calls++; return true; }
            var notice = new TrayNotice();
            notice.TryShow(dir.FullName, () => false);
            notice.TryShow(dir.FullName, Notify);
            notice.TryShow(dir.FullName, Notify);
            new TrayNotice().TryShow(dir.FullName, Notify);
            if (calls != 1) throw new Exception("one-time tray notice");
            var model = ModelVariant.All[0];
            var links = new LocalModels(dir.FullName);
            var fixture = Directory.CreateDirectory(Path.Combine(dir.FullName, "imports")).FullName;
            var fakePair = model with { Files = model.Files.Select(f => f with { Size = 1, Hash = Convert.ToHexStringLower(SHA256.HashData(new byte[] { 42 })) }).ToArray() };
            var defaultFile = Path.Combine(dir.FullName, "model-path.txt");
            File.WriteAllText(defaultFile, "unchanged");
            foreach (var f in fakePair.Files)
            {
                var path = Path.Combine(fixture, f.Name);
                File.WriteAllBytes(path, [42]);
                if (LocalModels.Identify(path) != model) throw new Exception("model detection");
            }
            await links.Link(fakePair, fixture, default);
            if (new LocalModels(dir.FullName).Get(model) != fixture || links.Get(ModelVariant.All[1]) != null)
                throw new Exception("independent import");
            File.WriteAllBytes(Path.Combine(fixture, fakePair.Files[1].Name), [41]);
            try { await links.Link(fakePair, fixture, default); throw new Exception("bad checksum"); }
            catch (IOException) { }
            links.Unlink(model);
            if (Directory.GetFiles(fixture).Length != 2 || File.ReadAllText(defaultFile) != "unchanged" || links.Get(model) != null)
                throw new Exception("unlink");
            var profile = Path.Combine(dir.FullName, "configured");
            File.WriteAllText(profile, "1");
            if (ModelVariant.Read(profile) != model) throw new Exception("legacy profile");
            long[] sizes = [2520744608, 4711449248, 1019142080, 1887919040];
            for (int i = 0; i < 4; i++)
            {
                var v = ModelVariant.All[i];
                v.Save(profile);
                if (v.Size != sizes[i] || ModelVariant.Read(profile) != v ||
                    v.Files[1].Name != "mmproj-" + v.Files[0].Name) throw new Exception("model pair");
                foreach (var f in v.Files)
                    foreach (var mirror in new[] { true, false })
                    {
                        Uri u = f.Source(mirror);
                        if (f.Hash.Length != 64 || !f.Allows(u, mirror) || !u.AbsolutePath.Contains(v.Repo.Scale + "-GGUF/resolve/") ||
                            !u.AbsolutePath.EndsWith(v.Id + ".gguf")) throw new Exception("artifact source");
                    }
            }
            var preserved = Path.Combine(dir.FullName, ModelVariant.All[3].Files[0].Name + ".part");
            File.WriteAllText(preserved, "resume");
            var parts = Assets.PartialPaths(dir.FullName, dir.FullName, true, model).ToArray();
            var other = Assets.PartialPaths(dir.FullName, dir.FullName, false, model).Last();
            var complete = Path.Combine(dir.FullName, model.Files[1].Name);
            foreach (var file in parts.Append(other).Append(complete)) File.WriteAllText(file, "sample");
            Assets.Discard(dir.FullName, dir.FullName, true, model);
            if (!File.Exists(preserved) || parts.Any(File.Exists) || !File.Exists(other) || !File.Exists(complete))
                throw new Exception("partial-file removal scope");
            var config = Path.Combine(dir.FullName, "shortcut.txt");
            var custom = new Shortcut(2, 119);
            custom.Save(config);
            if (Shortcut.Load(config) != custom) throw new Exception("save");
            Shortcut.Default.Save(config);
            if (Shortcut.Load(config) != Shortcut.Default) throw new Exception("reset");
            var a = new Asset("test", Convert.ToHexStringLower(SHA256.HashData(new byte[] { 1, 2, 3, 4 })), 4, Repo: model.Repo);
            var p = Path.Combine(dir.FullName, a.Name);
            File.WriteAllBytes(p + ".part", [1, 2]);
            var plan = new DownloadPlan(true, new() { [a] = Assets.Remaining(a, dir.FullName) });
            var b = new Asset("next", a.Hash, 6);
            var resumed = new DownloadPlan(false, new() { [a] = 2, [b] = 6 });
            var consent = new ResumeApproval(dir.FullName);
            var next = new DownloadPlan(false, new() { [a] = 0, [b] = 5 });
            if (consent.Matches(model, fixture, true, resumed)) throw new Exception("first download");
            consent.Save(model, fixture, true, resumed);
            if (!new ResumeApproval(dir.FullName).Matches(model, fixture, true, next) ||
               consent.Matches(model, fixture, true, next with { Mirror = true }) ||
               consent.Matches(model, fixture, false, next) || consent.Matches(model, dir.FullName, true, next) ||
               consent.Matches(ModelVariant.All[1], fixture, true, next) ||
               consent.Matches(model, fixture, true, new(false, new() { [a] = 3, [b] = 2 })))
                throw new Exception("resume consent");
            consent.Clear(model);
            if (consent.Matches(model, fixture, true, next)) throw new Exception("discard consent");
            if (resumed.Size != 10 || resumed.Available != 2 || resumed.Through(a, 2) != 2 ||
               resumed.Through(a, 4) != 4 || resumed.Through(b, 0) != 4 || resumed.Through(b, 6) != 10)
                throw new Exception("aggregate progress");
            if (plan.Total != 2 || !a.Allows(a.Source(true), true) || a.Allows(a.Source(false), true) ||
                !a.Allows(new Uri("https://cdn-lfs-cn-1.modelscope.cn/x"), true) ||
                a.Allows(new Uri("https://modelscope.cn.example.org/x"), true)) throw new Exception("source/estimate");
            var engine = new Asset("engine.zip", "", 123, true);
            if (engine.Source(true).Host != "gh-proxy.com" || engine.Allows(engine.Source(false), true)) throw new Exception("engine");
            foreach (var code in new[] { HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.Found, HttpStatusCode.RequestedRangeNotSatisfiable })
            {
                var handler = new Reject(code);
                using var failed = new HttpClient(handler);
                try { await Assets.Ensure(a, dir.FullName, new Progress<Meter>(), default, plan, failed); throw new Exception("unexpected transfer"); }
                catch (IOException ex) { if (code == HttpStatusCode.Forbidden && (!ex.Message.Contains("403") || !ex.Message.Contains("modelscope.cn") || !ex.Message.Contains(a.Name))) throw; }
                if (handler.Calls != 1 || new FileInfo(p + ".part").Length != 2) throw new Exception("fallback");
            }
            using var fake = new HttpClient(new Fake());
            await Assets.Ensure(a, dir.FullName, new Progress<Meter>(), default, plan, fake);
            if (!File.Exists(p)) throw new Exception("resume");
            File.WriteAllText(p, "other");
            try { await Assets.Ensure(a, dir.FullName, new Progress<Meter>(), default, plan, fake); throw new Exception("integrity"); }
            catch (IOException) when (File.ReadAllText(p) == "other") { }
        }
        finally { dir.Delete(true); }
    }
}
