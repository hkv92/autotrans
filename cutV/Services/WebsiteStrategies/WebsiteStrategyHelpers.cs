using OpenQA.Selenium;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading;

namespace cutV.Services.WebsiteStrategies
{
    /// <summary>
    /// Helper methods chung cho tất cả WebsiteStrategy
    /// Tái sử dụng logic: scroll, click, find elements, logging
    /// </summary>
    public static class WebsiteStrategyHelpers
    {
        /// <summary>
        /// Scroll element vào view (center)
        /// </summary>
        public static void ScrollIntoView(IWebDriver driver, IWebElement element, ILogger logger, string elementName = "element")
        {
            logger.Information("📜 Scroll {ElementName} vào view...", elementName);
            ((IJavaScriptExecutor)driver).ExecuteScript(
                "arguments[0].scrollIntoView({behavior: 'instant', block: 'center'});",
                element);
            Thread.Sleep(200);
        }

        /// <summary>
        /// Click element bằng JavaScript (bypass các vấn đề về visibility)
        /// </summary>
        public static void ClickElement(IWebDriver driver, IWebElement element, ILogger logger, string elementName = "element")
        {
            logger.Information("🖱️ Click vào {ElementName}...", elementName);
            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", element);
        }

        /// <summary>
        /// Tìm element với nhiều selectors (fallback)
        /// Trả về element đầu tiên tìm thấy
        /// </summary>
        public static IWebElement? FindElementWithFallback(
            IWebDriver driver,
            List<By> selectors,
            ILogger logger,
            string elementName = "element")
        {
            logger.Information("🔍 Tìm {ElementName} với {Count} selectors...", elementName, selectors.Count);

            int index = 0;
            foreach (var selector in selectors)
            {
                try
                {
                    var elements = driver.FindElements(selector);
                    if (elements.Count > 0)
                    {
                        logger.Information("✅ Tìm thấy {ElementName} với selector #{Index}: {Selector}",
                            elementName, index + 1, selector);
                        return elements[0];
                    }
                }
                catch (Exception ex)
                {
                    logger.Warning(ex, "⚠️ Lỗi khi tìm {ElementName} với selector #{Index}", elementName, index + 1);
                }
                index++;
            }

            logger.Warning("⚠️ Không tìm thấy {ElementName} với {Count} selectors", elementName, selectors.Count);
            return null;
        }

        /// <summary>
        /// Tìm tất cả elements với nhiều selectors (fallback)
        /// Trả về danh sách elements đầu tiên tìm thấy (count > 0)
        /// </summary>
        public static IReadOnlyCollection<IWebElement>? FindElementsWithFallback(
            IWebDriver driver,
            List<By> selectors,
            ILogger logger,
            string elementName = "elements")
        {
            logger.Information("🔍 Tìm {ElementName} với {Count} selectors...", elementName, selectors.Count);

            int index = 0;
            foreach (var selector in selectors)
            {
                index++;
                try
                {
                    logger.Information("🔍 Thử selector #{Index}/{Total}: {Selector}", index, selectors.Count, selector);
                    var elements = driver.FindElements(selector);
                    logger.Information("   📊 Tìm thấy {Count} elements với selector #{Index}", elements.Count, index);

                    if (elements.Count > 0)
                    {
                        logger.Information("✅✅✅ SELECTOR #{Index} THÀNH CÔNG: {Selector}", index, selector);
                        logger.Information("✅ Tìm thấy {Count} {ElementName} với selector #{Index}/{Total}",
                            elements.Count, elementName, index, selectors.Count);
                        return elements;
                    }
                    else
                    {
                        logger.Information("   ❌ Selector #{Index} không tìm thấy elements", index);
                    }
                }
                catch (Exception ex)
                {
                    logger.Warning("   ⚠️ Selector #{Index} lỗi: {Message}", index, ex.Message);
                }
            }

            logger.Warning("⚠️ Không tìm thấy {ElementName} với {Count} selectors", elementName, selectors.Count);
            return null;
        }

        /// <summary>
        /// Kiểm tra menu có đóng không (sau khi click option)
        /// </summary>
        public static bool IsMenuClosed(IWebDriver driver, ILogger logger)
        {
            try
            {
                var menuStillOpen = driver.FindElements(By.CssSelector("[role='option'], [role='menuitem']")).Count > 0;
                if (menuStillOpen)
                {
                    logger.Warning("⚠️ Menu vẫn mở sau khi click");
                    return false;
                }
                else
                {
                    logger.Information("✅ Menu đã đóng - Option đã được chọn");
                    return true;
                }
            }
            catch
            {
                // Assume closed if error
                logger.Information("✅ Menu đã đóng (assume)");
                return true;
            }
        }

        /// <summary>
        /// Log danh sách options (để debug khi không tìm thấy option phù hợp)
        /// </summary>
        public static void LogAvailableOptions(IReadOnlyCollection<IWebElement> options, ILogger logger)
        {
            logger.Information("📋 Danh sách options có sẵn:");
            int idx = 0;
            foreach (var option in options)
            {
                try
                {
                    var text = option.Text?.Trim() ?? "";
                    if (!string.IsNullOrEmpty(text))
                    {
                        logger.Information("   [{Index}] {Text}", idx++, text);
                    }
                }
                catch { }
            }
        }

        /// <summary>
        /// Tìm option khớp với modelName trong danh sách options
        /// </summary>
        public static IWebElement? FindMatchingOption(
            IReadOnlyCollection<IWebElement> options,
            string modelName,
            ILogger logger,
            bool useDataValue = false)
        {
            logger.Information("🔍 Tìm option khớp với '{ModelName}' trong {Count} options...", modelName, options.Count);

            foreach (var option in options)
            {
                try
                {
                    var text = option.Text?.Trim() ?? "";
                    var dataValue = useDataValue ? (option.GetDomProperty("data-value") ?? "") : "";

                    // So sánh text hoặc data-value với modelName
                    if (text.Contains(modelName, StringComparison.OrdinalIgnoreCase) ||
                        dataValue.Contains(modelName, StringComparison.OrdinalIgnoreCase) ||
                        modelName.Contains(text, StringComparison.OrdinalIgnoreCase))
                    {
                        logger.Information("✅ Tìm thấy option khớp: Text='{Text}'{DataValue}",
                            text,
                            useDataValue ? $", DataValue='{dataValue}'" : "");
                        return option;
                    }
                }
                catch { }
            }

            logger.Warning("⚠️ Không tìm thấy option khớp với '{ModelName}'", modelName);
            return null;
        }

        /// <summary>
        /// Đợi một khoảng thời gian (với logging)
        /// </summary>
        public static void Wait(int milliseconds, ILogger logger, string reason = "")
        {
            if (!string.IsNullOrEmpty(reason))
            {
                logger.Information("⏳ Đợi {Ms}ms ({Reason})...", milliseconds, reason);
            }
            Thread.Sleep(milliseconds);
        }

        /// <summary>
        /// Thử click lại element nếu menu vẫn mở (retry logic)
        /// </summary>
        public static bool RetryClickIfMenuOpen(
            IWebDriver driver,
            IWebElement targetOption,
            ILogger logger,
            string elementName = "option")
        {
            try
            {
                var menuStillOpen = driver.FindElements(By.CssSelector("[role='option'], [role='menuitem']")).Count > 0;
                if (menuStillOpen)
                {
                    logger.Warning("⚠️ Menu vẫn mở, thử click lại {ElementName}...", elementName);

                    // Thử click vào element cha/con
                    var clickableChild = targetOption.FindElements(By.XPath(".//*[@role='menuitem' or @role='option']"));
                    if (clickableChild.Count > 0)
                    {
                        logger.Information("🔍 Tìm thấy child clickable, click vào child...");
                        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", clickableChild[0]);
                        Thread.Sleep(500);
                        return true;
                    }
                    else
                    {
                        // Thử click lại chính element đó
                        logger.Information("🔄 Thử click lại chính {ElementName}...", elementName);
                        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", targetOption);
                        Thread.Sleep(500);
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                logger.Warning(ex, "⚠️ Lỗi khi retry click {ElementName}", elementName);
                return false;
            }
        }

        /// <summary>
        /// Log thông tin element (tag, text, displayed, enabled)
        /// </summary>
        public static void LogElementInfo(IWebElement element, ILogger logger, string elementName = "element")
        {
            try
            {
                logger.Information("🔍 {ElementName} info: Tag={Tag}, Text='{Text}', Displayed={Displayed}, Enabled={Enabled}",
                    elementName,
                    element.TagName,
                    element.Text?.Trim() ?? "",
                    element.Displayed,
                    element.Enabled);
            }
            catch (Exception ex)
            {
                logger.Warning(ex, "⚠️ Không thể log info của {ElementName}", elementName);
            }
        }
    }
}

