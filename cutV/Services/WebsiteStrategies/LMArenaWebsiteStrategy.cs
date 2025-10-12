using OpenQA.Selenium;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace cutV.Services.WebsiteStrategies
{
    /// <summary>
    /// Strategy cho LMArena website
    /// </summary>
    public class LMArenaWebsiteStrategy : IWebsiteStrategy
    {
        public string WebsiteName => "LMArena";

        public List<By> GetInputSelectors()
        {
            return new List<By>
            {
                // ✅ VERIFIED 2025-10-10: Selector chính xác, tìm thấy 2-3 textareas
                By.CssSelector("textarea"),
            };
        }

        public List<By> GetSendButtonSelectors()
        {
            return new List<By>
            {
                // ✅ VERIFIED 2025-10-10: Selector chính xác, click thành công
                By.CssSelector("button[type='submit']:not([aria-label])"),
            };
        }

        public List<By> GetStopButtonSelectors()
        {
            // ✅ LMArena KHÔNG có nút Stop, nhưng có NÚT REGENERATE khi AI xong
            // → POLLING: Nút Regenerate XUẤT HIỆN = AI đã hoàn thành
            // → Selector: button svg.lucide-refresh-cw (icon làm mới)
            // ⚠️ LƯU Ý: Logic ngược với Gemini/ChatGPT:
            //    - Gemini: Đợi nút Stop BIẾN MẤT
            //    - LMArena: Đợi nút Regenerate XUẤT HIỆN
            return new List<By>
            {
                // Tìm nút Regenerate (AI đã xong khi nút này xuất hiện)
                By.CssSelector("button svg.lucide-refresh-cw"),
            };
        }

        public List<By> GetResponseContentSelectors()
        {
            return new List<By>
            {
                // ✅ VERIFIED 2025-10-10: Luôn tìm thấy response, số lượng tăng theo số lần hỏi/đáp (1→2→3→4→5→6→7)
                By.CssSelector("div.prose.prose-sm"),
            };
        }

        public bool SupportsStopButton()
        {
            // LMArena không có nút Stop → Dùng refresh page
            return false;
        }

        public bool SupportsModelSelection()
        {
            // LMArena hỗ trợ chọn model
            return true;
        }

        public List<By> GetModelSelectors()
        {
            // DEPRECATED - Dùng SelectModel() thay thế
            return new List<By>();
        }

        /// <summary>
        /// Chọn model trên LMArena (77+ models)
        /// Updated 2025-10-09: Sử dụng helpers để giảm code trùng lặp
        /// </summary>
        public bool SelectModel(IWebDriver driver, string modelName, ILogger logger)
        {
            try
            {
                // ========== BƯỚC 1: TÌM MODEL DROPDOWN ==========
                logger.Information("🔍 LMArena: [1/3] Tìm model dropdown với aria-haspopup='dialog'...");

                // ✅ VERIFIED 2025-10-10: Selector chính xác, luôn tìm thấy model dropdown
                var modelDropdowns = driver.FindElements(By.CssSelector("button[role='combobox'][aria-haspopup='dialog']"));
                if (modelDropdowns.Count == 0)
                {
                    logger.Warning("⚠️ LMArena: Không tìm thấy model dropdown");
                    return false;
                }

                var modelDropdown = modelDropdowns[0];
                logger.Information("✅ Tìm thấy model dropdown với aria-haspopup='dialog'");
                logger.Information("🔍 Model dropdown text: '{Text}'", modelDropdown.Text);

                // ========== BƯỚC 2: CLICK VÀO MODEL DROPDOWN ĐỂ MỞ ==========
                logger.Information("🔍 LMArena: [2/3] Click vào model dropdown để mở...");
                try
                {
                    WebsiteStrategyHelpers.ScrollIntoView(driver, modelDropdown, logger, "model dropdown");
                    WebsiteStrategyHelpers.ClickElement(driver, modelDropdown, logger, "model dropdown");
                    WebsiteStrategyHelpers.Wait(800, logger, "đợi dropdown mở và load options");
                }
                catch (Exception ex)
                {
                    logger.Warning(ex, "⚠️ Lỗi khi click vào model dropdown");
                    return false;
                }

                // ========== BƯỚC 3: TÌM VÀ CHỌN MODEL ==========
                logger.Information("🔍 LMArena: [3/3] Tìm và chọn model '{ModelName}'...", modelName);

                // ✅ VERIFIED 2025-10-10: Selector chính xác, tìm thấy 80 model options
                var allOptions = driver.FindElements(By.CssSelector("[role='option']"));
                logger.Information("✅ Tìm thấy {Count} model options", allOptions.Count);

                if (allOptions.Count == 0)
                {
                    logger.Warning("⚠️ LMArena: Không tìm thấy options trong dropdown");
                    return false;
                }

                // Tìm option khớp với modelName
                var targetOption = WebsiteStrategyHelpers.FindMatchingOption(
                    allOptions, modelName, logger, useDataValue: true);

                if (targetOption == null)
                {
                    logger.Warning("⚠️ LMArena: Không tìm thấy option khớp với '{ModelName}'", modelName);
                    // Log tất cả options để debug
                    WebsiteStrategyHelpers.LogAvailableOptions(allOptions, logger);

                    // Đóng dropdown
                    WebsiteStrategyHelpers.ClickElement(driver, modelDropdown, logger, "model dropdown (đóng)");
                    WebsiteStrategyHelpers.Wait(300, logger, "đợi dropdown đóng");
                    return false;
                }

                // Scroll option vào view
                WebsiteStrategyHelpers.ScrollIntoView(driver, targetOption, logger, "target option");
                WebsiteStrategyHelpers.Wait(300, logger, "đợi sau khi scroll");

                // Log info
                WebsiteStrategyHelpers.LogElementInfo(targetOption, logger, "target option");

                // Click vào option
                WebsiteStrategyHelpers.ClickElement(driver, targetOption, logger, $"option '{targetOption.Text}'");
                WebsiteStrategyHelpers.Wait(500, logger, "đợi sau khi click");

                // Kiểm tra xem menu có đóng không
                WebsiteStrategyHelpers.IsMenuClosed(driver, logger);

                logger.Information("✅ LMArena: Đã chọn model '{ModelName}' thành công", modelName);
                return true;
            }
            catch (Exception ex)
            {
                logger.Warning(ex, "⚠️ LMArena: Lỗi khi chọn model");
                return false;
            }
        }
    }
}

