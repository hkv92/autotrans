using OpenQA.Selenium;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace cutV.Services.WebsiteStrategies
{
    /// <summary>
    /// Strategy cho Gemini website (Updated 2025-10-09)
    /// </summary>
    public class GeminiWebsiteStrategy : IWebsiteStrategy
    {
        public string WebsiteName => "Gemini";

        public List<By> GetInputSelectors()
        {
            return new List<By>
            {
                // ✅ VERIFIED 2025-10-10: Selector chính xác, đã test thành công
                By.CssSelector("div.ql-editor.textarea.new-input-ui[contenteditable='true']"),
            };
        }

        public List<By> GetSendButtonSelectors()
        {
            return new List<By>
            {
                // ✅ VERIFIED 2025-10-10: Selector chính xác, đã test thành công
                By.CssSelector("button.send-button.submit"),
            };
        }

        public List<By> GetStopButtonSelectors()
        {
            return new List<By>
            {
                // ✅ Selector chính xác - đã test thành công (2025-10-11)
                // Dùng để NHẬN DIỆN AI đã trả lời xong (polling đợi nút Stop biến mất)
                By.CssSelector("button.send-button.stop")
            };
        }

        public List<By> GetResponseContentSelectors()
        {
            return new List<By>
            {
                // ✅ Selector mới nhất (2025-10-09)
                By.CssSelector("div.markdown.markdown-main-panel"),
                // Fallback
                By.CssSelector("message-content div.markdown"),
                By.CssSelector("code[data-test-id='code-content']"),
                By.CssSelector("code.code-container"),
                By.CssSelector("pre code"),
                By.CssSelector("code"),
            };
        }

        public bool SupportsStopButton()
        {
            // Gemini có nút Stop
            return true;
        }

        public bool SupportsModelSelection()
        {
            // Gemini CÓ hỗ trợ chọn model (Flash / Pro)
            return true;
        }

        public List<By> GetModelSelectors()
        {
            // DEPRECATED - Dùng SelectModel() thay thế
            return new List<By>();
        }

        /// <summary>
        /// Chọn model trên Gemini (Flash hoặc Pro)
        /// Updated 2025-10-09: Đồng bộ logging với LMArena, sử dụng helpers
        /// </summary>
        public bool SelectModel(IWebDriver driver, string modelName, ILogger logger)
        {
            try
            {
                // ========== BƯỚC 1: TÌM MODEL BUTTON ==========
                logger.Information("🔍 Gemini: [1/4] Tìm model button...");

                // ✅ CÁCH MỚI: Tìm button với class cụ thể
                IWebElement? modelButton = null;
                string? successfulModelButtonSelector = null;
                try
                {
                    logger.Information("🔍 [MODEL BUTTON] Thử selector #1: button.gds-mode-switch-button.logo-pill-btn");
                    var modelButtons = driver.FindElements(By.CssSelector("button.gds-mode-switch-button.logo-pill-btn"));
                    logger.Information("   📊 Tìm thấy {Count} buttons với selector #1", modelButtons.Count);

                    if (modelButtons.Count > 0)
                    {
                        modelButton = modelButtons[0];
                        successfulModelButtonSelector = "button.gds-mode-switch-button.logo-pill-btn";
                        logger.Information("✅✅✅ [MODEL BUTTON] SELECTOR #1 THÀNH CÔNG: button.gds-mode-switch-button.logo-pill-btn");
                        logger.Information("🔍 Model button text: '{Text}'", modelButton.Text);
                    }
                    else
                    {
                        logger.Information("   ❌ Selector #1 không tìm thấy buttons");
                    }
                }
                catch (Exception ex)
                {
                    logger.Warning(ex, "⚠️ Selector #1 lỗi: {Message}", ex.Message);
                }

                // ✅ FALLBACK: Tìm button có text chứa "Pro" hoặc "Flash"
                if (modelButton == null)
                {
                    logger.Information("🔍 [MODEL BUTTON] Thử selector #2 (Fallback): button có text 'Pro'/'Flash'");
                    var allButtons = driver.FindElements(By.CssSelector("button"));
                    logger.Information("   📊 Tìm thấy {Count} buttons tổng cộng", allButtons.Count);

                    foreach (var btn in allButtons)
                    {
                        try
                        {
                            var text = btn.Text;
                            if (!string.IsNullOrEmpty(text) &&
                                (text.Contains("Pro", StringComparison.OrdinalIgnoreCase) ||
                                 text.Contains("Flash", StringComparison.OrdinalIgnoreCase)))
                            {
                                modelButton = btn;
                                successfulModelButtonSelector = "button (text contains Pro/Flash)";
                                logger.Information("✅✅✅ [MODEL BUTTON] SELECTOR #2 THÀNH CÔNG: button có text '{Text}'", text);
                                break;
                            }
                        }
                        catch { }
                    }

                    if (modelButton == null)
                    {
                        logger.Information("   ❌ Selector #2 không tìm thấy button phù hợp");
                    }
                }

                if (modelButton == null)
                {
                    logger.Warning("⚠️ Gemini: Không tìm thấy model button");
                    return false;
                }

                // ========== BƯỚC 2: CLICK VÀO MODEL BUTTON ĐỂ MỞ MENU ==========
                logger.Information("🔍 Gemini: [2/4] Click vào model button để mở menu...");
                WebsiteStrategyHelpers.ScrollIntoView(driver, modelButton, logger, "model button");
                WebsiteStrategyHelpers.ClickElement(driver, modelButton, logger, "model button");
                WebsiteStrategyHelpers.Wait(1000, logger, "đợi menu render");

                // ========== BƯỚC 3: TÌM MENU ITEMS ==========
                logger.Information("🔍 Gemini: [3/4] Tìm menu items...");

                // Thử tìm bằng role="menuitem" hoặc button.bard-mode-list-button
                var menuItemSelectors = new List<By>
                {
                    By.CssSelector("button.bard-mode-list-button[role='menuitem']"),
                    By.CssSelector("[role='menuitem']"),
                    By.CssSelector("[role='option']"),
                };

                logger.Information("🔍 [MENU ITEMS] Tìm menu items với {Count} selectors...", menuItemSelectors.Count);
                var menuItems = WebsiteStrategyHelpers.FindElementsWithFallback(
                    driver, menuItemSelectors, logger, "menu items");

                if (menuItems == null || menuItems.Count == 0)
                {
                    logger.Warning("⚠️ Gemini: Không tìm thấy menu items");
                    return false;
                }

                logger.Information("✅ Gemini: Tìm thấy {Count} menu items", menuItems.Count);

                // Tìm Flash và Pro options
                IWebElement? flashOption = null;
                IWebElement? proOption = null;

                foreach (var item in menuItems)
                {
                    try
                    {
                        var text = item.Text?.Trim();
                        logger.Information("   - Menu item: '{Text}'", text);

                        if (!string.IsNullOrEmpty(text))
                        {
                            if (text.Contains("2.5 Flash", StringComparison.OrdinalIgnoreCase) && flashOption == null)
                            {
                                flashOption = item;
                                logger.Information("   ✅ Đây là Flash option");
                            }
                            else if (text.Contains("2.5 Pro", StringComparison.OrdinalIgnoreCase) && proOption == null)
                            {
                                proOption = item;
                                logger.Information("   ✅ Đây là Pro option");
                            }
                        }
                    }
                    catch { }
                }

                // ✅ FALLBACK: Nếu không tìm thấy bằng role, thử tìm bằng div
                if (flashOption == null || proOption == null)
                {
                    logger.Information("🔄 Gemini: Fallback - Tìm bằng div...");
                    var allDivs = driver.FindElements(By.TagName("div"));

                    if (flashOption == null)
                    {
                        flashOption = allDivs.FirstOrDefault(d =>
                        {
                            try
                            {
                                var text = d.Text?.Trim();
                                return !string.IsNullOrEmpty(text) &&
                                       text.Contains("2.5 Flash", StringComparison.OrdinalIgnoreCase) &&
                                       !text.Contains("2.5 Pro", StringComparison.OrdinalIgnoreCase) &&
                                       text.Length < 100;
                            }
                            catch { return false; }
                        });
                    }

                    if (proOption == null)
                    {
                        proOption = allDivs.FirstOrDefault(d =>
                        {
                            try
                            {
                                var text = d.Text?.Trim();
                                return !string.IsNullOrEmpty(text) &&
                                       text.Contains("2.5 Pro", StringComparison.OrdinalIgnoreCase) &&
                                       !text.Contains("Flash", StringComparison.OrdinalIgnoreCase) &&
                                       text.Length < 100;
                            }
                            catch { return false; }
                        });
                    }
                }

                if (flashOption == null || proOption == null)
                {
                    logger.Warning("⚠️ Gemini: Không tìm thấy đủ 2 models (Flash & Pro)");
                    // Log available options
                    if (menuItems != null && menuItems.Count > 0)
                    {
                        WebsiteStrategyHelpers.LogAvailableOptions(menuItems, logger);
                    }
                    return false;
                }

                logger.Information("✅ Gemini: Tìm thấy 2 models (Flash & Pro)");

                // ========== BƯỚC 4: CHỌN MODEL PHÙ HỢP ==========
                logger.Information("🔍 Gemini: [4/4] Chọn model '{ModelName}'...", modelName);

                // Xác định model nào cần click dựa vào modelName
                IWebElement? targetOption = null;
                if (modelName.Contains("flash", StringComparison.OrdinalIgnoreCase))
                {
                    targetOption = flashOption;
                    logger.Information("🎯 Gemini: Chọn Flash model");
                }
                else if (modelName.Contains("pro", StringComparison.OrdinalIgnoreCase))
                {
                    targetOption = proOption;
                    logger.Information("🎯 Gemini: Chọn Pro model");
                }

                if (targetOption == null)
                {
                    logger.Warning("⚠️ Gemini: Không tìm thấy model phù hợp với '{ModelName}'", modelName);
                    // Đóng menu
                    WebsiteStrategyHelpers.ClickElement(driver, modelButton, logger, "model button (đóng menu)");
                    WebsiteStrategyHelpers.Wait(300, logger, "đợi menu đóng");
                    return false;
                }

                // Scroll option vào view
                WebsiteStrategyHelpers.ScrollIntoView(driver, targetOption, logger, "target option");

                // Log info
                WebsiteStrategyHelpers.LogElementInfo(targetOption, logger, "target option");

                // Click vào option
                WebsiteStrategyHelpers.ClickElement(driver, targetOption, logger, $"option '{targetOption.Text}'");
                WebsiteStrategyHelpers.Wait(500, logger, "đợi sau khi click");

                // Kiểm tra xem menu có đóng không
                if (!WebsiteStrategyHelpers.IsMenuClosed(driver, logger))
                {
                    // Thử click lại
                    WebsiteStrategyHelpers.RetryClickIfMenuOpen(driver, targetOption, logger, "target option");
                }

                logger.Information("✅ Gemini: Đã chọn model '{ModelName}' thành công", modelName);
                return true;
            }
            catch (Exception ex)
            {
                logger.Warning(ex, "⚠️ Gemini: Lỗi khi chọn model");
                return false;
            }
        }
    }
}

