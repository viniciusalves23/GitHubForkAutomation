//using OpenQA.Selenium;
//using OpenQA.Selenium.Chrome;

//namespace GitHubForkAutomation
//{
//    public class Worker : BackgroundService
//    {
//        private readonly List<string> _templateUrls =
//        [
//            "https://themewagon.github.io/feane/",
//        ];

//        protected override Task ExecuteAsync(CancellationToken stoppingToken)
//        {
//            using var driver = InitializeChromeDriver();

//            foreach (var templateUrl in _templateUrls)
//            {
//                if (stoppingToken.IsCancellationRequested) break;

//                string templateName = ExtractTemplateName(templateUrl);
//                string repoUrl = $"https://github.com/themewagon/{templateName}";
//                string newRepoName = $"Alportech.Template.{templateName}";

//                Console.WriteLine($"Processando: {templateName}");

//                ForkRepository(driver, repoUrl, newRepoName);
//                ConfigureGitHubPages(driver, newRepoName);
//            }

//            return Task.CompletedTask;
//        }

//        private static ChromeDriver InitializeChromeDriver()
//        {
//            var options = new ChromeOptions
//            {
//                // Define o caminho do executável do Chrome (caso necessário)
//                BinaryLocation = @"C:\Program Files\Google\Chrome\Application\chrome.exe"
//            };

//            // Define o caminho do perfil do Chrome
//            options.AddArgument(@"--user-data-dir=C:\Users\vinicius.alves\AppData\Local\Google\Chrome\User Data");
//            options.AddArgument("--profile-directory=Profile 7");

//            // Outras opções úteis
//            options.AddArgument("--start-maximized");
//            options.AddArgument("--disable-infobars");
//            options.AddArgument("--disable-blink-features=AutomationControlled");

//            return new ChromeDriver(options);
//        }

//        private static string ExtractTemplateName(string url)
//        {
//            return url.Split('/')[3]; // Pega o nome do template
//        }

//        private static void ForkRepository(ChromeDriver driver, string repoUrl, string newRepoName)
//        {
//            driver.Navigate().GoToUrl(repoUrl);
//            Thread.Sleep(2000);

//            try
//            {
//                var forkButton = driver.FindElement(By.Id("fork-button"));
//                forkButton.Click();
//                Thread.Sleep(5000);

//                var nameInput = driver.FindElement(By.CssSelector("input[data-component='input']"));
//                nameInput.SendKeys(Keys.Control + "a");
//                nameInput.SendKeys(Keys.Backspace);
//                Thread.Sleep(2000);
//                nameInput.SendKeys(newRepoName);

//                IWebElement createForkButton = null!;
//                Thread.Sleep(5000);
//                createForkButton = driver.FindElement(By.XPath("//button[contains(@class, 'prc-Button-ButtonBase-c50BI')]//span[contains(text(), 'Create fork')]"));
//                createForkButton.Click();
//                Thread.Sleep(5000);
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Erro ao fazer fork do tema {newRepoName}: {ex.Message}");
//            }
//        }

//        private static void ConfigureGitHubPages(ChromeDriver driver, string repoName)
//        {
//            string settingsUrl = $"https://github.com/Alportech-Web/{repoName}/settings/pages";
//            driver.Navigate().GoToUrl(settingsUrl);
//            Thread.Sleep(5000);

//            try
//            {
//                var branchButton = driver.FindElement(By.Id("pages_select_branch-button"));
//                branchButton.Click();
//                Thread.Sleep(3000);

//                // Tenta encontrar a opção "main" primeiro
//                var mainBranchOptions = driver.FindElements(By.CssSelector("li[data-name='main'] button"));
//                var masterBranchOptions = driver.FindElements(By.CssSelector("li[data-name='master'] button"));

//                if (mainBranchOptions.Count > 0)
//                {
//                    mainBranchOptions[0].Click();
//                }
//                else if (masterBranchOptions.Count > 0)
//                {
//                    masterBranchOptions[0].Click();
//                }
//                else
//                {
//                    Console.WriteLine($"Nenhuma das branches 'main' ou 'master' encontrada, para o tema {repoName}");
//                }

//                Thread.Sleep(3000);

//                var saveButton = driver.FindElement(By.CssSelector("button[data-target='pages-jekyll-config.submitButton']"));
//                saveButton.Click();
//                Thread.Sleep(3000);
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Erro ao configurar GitHub Pages para o tema {repoName}: {ex.Message}");
//            }
//        }
//    }
//}

using System.Net.Http.Headers;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using Newtonsoft.Json.Linq;

namespace GitHubForkAutomation
{
    public class Worker : BackgroundService
    {
        private const string GitHubToken = ""; // Substitua pelo seu token
        private const string GitHubUsername = "Alportech-Web"; // Substitua pelo seu usuário ou organização
        private readonly HttpClient _httpClient = new();

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var repoNames = await GetThemeWagonRepositories();
            if (repoNames.Count == 0)
            {
                Console.WriteLine("Nenhum repositório encontrado.");
                return;
            }

            using var driver = InitializeChromeDriver();

            foreach (var repoName in repoNames)
            {
                if (stoppingToken.IsCancellationRequested) break;

                string repoUrl = $"https://github.com/themewagon/{repoName}";
                string newRepoName = $"Alportech.Template.{repoName}";

                Console.WriteLine($"Processando: {repoName}");

                ForkRepository(driver, repoUrl, newRepoName);
                ConfigureGitHubPages(driver, newRepoName);
            }
        }

        private async Task<List<string>> GetThemeWagonRepositories()
        {
            _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Mozilla", "5.0"));
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("token", GitHubToken);

            var repoNames = new List<string>();
            int page = 1;

            while (true)
            {
                string url = $"https://api.github.com/orgs/themewagon/repos?per_page=100&page={page}";
                var response = await _httpClient.GetStringAsync(url);
                var jsonResponse = JArray.Parse(response);

                if (jsonResponse.Count == 0)
                    break;

                foreach (var repo in jsonResponse)
                {
                    repoNames.Add(repo["name"]?.ToString() ?? "");
                }

                page++;
            }

            return repoNames;
        }

        private static ChromeDriver InitializeChromeDriver()
        {
            var options = new ChromeOptions
            {
                BinaryLocation = @"C:\Program Files\Google\Chrome\Application\chrome.exe"
            };

            options.AddArgument(@"--user-data-dir=C:\Users\vinicius.alves\AppData\Local\Google\Chrome\User Data");
            options.AddArgument("--profile-directory=Profile 7");
            options.AddArgument("--start-maximized");
            options.AddArgument("--disable-infobars");
            options.AddArgument("--disable-blink-features=AutomationControlled");

            return new ChromeDriver(options);
        }

        private static void ForkRepository(ChromeDriver driver, string repoUrl, string newRepoName)
        {
            driver.Navigate().GoToUrl(repoUrl);
            Thread.Sleep(2000);

            try
            {
                var forkButton = driver.FindElement(By.Id("fork-button"));
                forkButton.Click();
                Thread.Sleep(5000);

                var nameInput = driver.FindElement(By.CssSelector("input[data-component='input']"));
                nameInput.SendKeys(Keys.Control + "a");
                nameInput.SendKeys(Keys.Backspace);
                Thread.Sleep(2000);
                nameInput.SendKeys(newRepoName);

                IWebElement createForkButton = null!;
                Thread.Sleep(5000);
                createForkButton = driver.FindElement(By.XPath("//button[contains(@class, 'prc-Button-ButtonBase-c50BI')]//span[contains(text(), 'Create fork')]"));
                createForkButton.Click();
                Thread.Sleep(5000);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao fazer fork do tema {newRepoName}: {ex.Message}");
            }
        }

        private static void ConfigureGitHubPages(ChromeDriver driver, string repoName)
        {
            string settingsUrl = $"https://github.com/Alportech-Web/{repoName}/settings/pages";
            driver.Navigate().GoToUrl(settingsUrl);
            Thread.Sleep(5000);

            try
            {
                var branchButton = driver.FindElement(By.Id("pages_select_branch-button"));
                branchButton.Click();
                Thread.Sleep(3000);

                // Tenta encontrar a opção "main" primeiro
                var mainBranchOptions = driver.FindElements(By.CssSelector("li[data-name='main'] button"));
                var masterBranchOptions = driver.FindElements(By.CssSelector("li[data-name='master'] button"));

                if (mainBranchOptions.Count > 0)
                {
                    mainBranchOptions[0].Click();
                }
                else if (masterBranchOptions.Count > 0)
                {
                    masterBranchOptions[0].Click();
                }
                else
                {
                    Console.WriteLine($"Nenhuma das branches 'main' ou 'master' encontrada, para o tema {repoName}");
                }

                Thread.Sleep(3000);

                var saveButton = driver.FindElement(By.CssSelector("button[data-target='pages-jekyll-config.submitButton']"));
                saveButton.Click();
                Thread.Sleep(3000);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao configurar GitHub Pages para o tema {repoName}: {ex.Message}");
            }
        }
    }
}