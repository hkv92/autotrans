# 🌐 WORKFLOW: ESSENTIAL GIT OPERATIONS

## 📍 NAVIGATION
← Quay lại: ../0.md (Master Workflow)

## 🎯 KHI NÀO DÙNG
- **Git operations**: commit, push, pull, status
- **Backup strategies**: commit-based backup aligned với 0.md
- **Basic troubleshooting**: push/pull issues, network problems
- **Repository maintenance**: essential cleanup operations

## 🚨🚨🚨 LUẬT TUYỆT ĐỐI - ALIGNED VỚI 0.MD 🚨🚨🚨

### **⚠️ BACKUP STRATEGY - THEO 0.MD APPROACH**

**🔴 MANDATORY BACKUP SEQUENCE:**
```
1. KIỂM TRA TRẠNG THÁI → git status
2. TẠO BACKUP COMMIT → git commit -m "BACKUP: Before [task-name]"
3. THỰC HIỆN CHANGES → Make code modifications
4. COMMIT COMPLETION → git commit -m "COMPLETE: [task-name]"
```

### **🔴 CRITICAL RULES:**
- **FOLLOW 0.MD APPROACH** - Consistent với master workflow
- **SIMPLE BACKUP** - Không dùng --allow-empty, chỉ regular commits
- **DESCRIPTIVE MESSAGES** - Clear task descriptions
- **WORK ON MAIN BRANCH** - Không tạo branches trừ khi cần thiết

## 📋 SECTION 1: ESSENTIAL GIT OPERATIONS

### **🔍 1.1: KIỂM TRA TRẠNG THÁI (STATUS CHECK)**

#### **📋 BASIC STATUS COMMANDS:**
```bash
git status                    # Trạng thái working directory
git log --oneline -5         # 5 commits gần nhất
git remote -v                # Remote repositories
```

#### **🔍 STATUS INTERPRETATION:**
- **"nothing to commit, working tree clean"** → Ready for operations
- **"Changes not staged"** → Files modified, cần add
- **"Changes to be committed"** → Files staged, ready to commit
- **"Your branch is ahead by X commits"** → Cần push

### **💾 1.2: COMMIT WORKFLOW - ALIGNED VỚI 0.MD**

#### **📋 SIMPLIFIED COMMIT SEQUENCE:**
```bash
# Bước 1: Check và stage
git status
git add .                    # Add all changes

# Bước 2: Create commit với 0.md format
git commit -m "BACKUP: Before [task-name]"
# HOẶC
git commit -m "COMPLETE: [task-name]"

# Bước 3: Verify
git log --oneline -3
```

#### **🔧 COMMIT MESSAGE STANDARDS - THEO 0.MD:**
- **"BACKUP: Before [task-name]"** → Backup commits trước task
- **"COMPLETE: [task-name]"** → Task completion commits
- **"FIX: [description]"** → Bug fixes
- **"FEATURE: [description]"** → New features

### **🚀 1.3: PUSH TO REMOTE**

#### **📋 SIMPLIFIED PUSH SEQUENCE:**
```bash
# Bước 1: Verify ready to push
git status
git log --oneline -3

# Bước 2: Push to remote
git push origin main
# HOẶC
git push                     # If upstream configured

# Bước 3: Verify success
git status
```

#### **🚨 PUSH TROUBLESHOOTING:**
- **Network issues** → Retry push
- **Large repository** → See Section 2 troubleshooting
- **Authentication** → Check credentials

### **⬇️ 1.4: PULL FROM REMOTE**

#### **📋 SIMPLIFIED PULL SEQUENCE:**
```bash
# Bước 1: Ensure clean working tree
git status

# Bước 2: Pull changes
git pull origin main
# HOẶC
git pull

# Bước 3: Verify success
git status
git log --oneline -5
```

#### **🔧 CONFLICT RESOLUTION:**
- **Merge conflicts** → Resolve manually, then commit
- **Fast-forward** → Clean pull, no issues

## 📋 SECTION 2: BACKUP STRATEGIES - ALIGNED VỚI 0.MD

### **💾 2.1: GIT COMMIT BACKUP - THEO 0.MD APPROACH**

#### **📋 BACKUP WORKFLOW:**
```bash
# Bước 1: Check current state
git status

# Bước 2: Create backup commit (regular commit, not empty)
git add -A
git commit -m "BACKUP: Before [task-name]"

# Bước 3: Verify backup created
git log --oneline -3

# Bước 4: After completing work
git add -A
git commit -m "COMPLETE: [task-name]"
```

#### **🔧 BACKUP APPROACH - CONSISTENT VỚI 0.MD:**
- **Regular commits** thay vì empty commits
- **Simple messages** theo 0.md format
- **Work on main branch** không tạo branches
- **Double safety** với file backup nếu cần

### **🗂️ 2.2: FILE BACKUP - KHI CẦN THIẾT**

#### **📋 FILE BACKUP SEQUENCE - THEO 0.MD:**
```bash
# Tạo backup folder nếu chưa có
mkdir -p backup

# Copy files cần sửa với timestamp
cp [file-cần-sửa] backup/[filename]_$(date +%Y%m%d_%H%M%S).bak

# Verify backup
ls -la backup/
```

#### **📁 BACKUP STRUCTURE - SIMPLIFIED:**
```
backup/
├── filename_20241211_143022.bak    # Individual file backups
├── filename_20241211_120000.bak    # Previous backups
└── ...
```

### **🔄 2.3: ROLLBACK PROCEDURES - THEO 0.MD**

#### **📋 ROLLBACK OPTIONS - ALIGNED VỚI 0.MD:**

**Option 1: Git Revert (Recommended - theo 0.md)**
```bash
# Revert specific commit (keeps history)
git revert <commit-hash>
```

**Option 2: Git Reset (Hard rollback - theo 0.md)**
```bash
# Reset to backup commit (loses commits after backup)
git reset --hard <backup-commit-hash>
# WARNING: Loses all commits after backup point
```

**Option 3: File Restore (From backup folder)**
```bash
# Restore from file backup
cp backup/[filename]_[timestamp].bak [original-file]
git add [original-file]
git commit -m "RESTORE: [filename] from backup"
```

#### **🚨 ROLLBACK DECISION - SIMPLE APPROACH:**
- **Soft rollback** → `git revert` (keeps history)
- **Hard rollback** → `git reset --hard` (clean slate)
- **File restore** → Copy from backup/ folder

## 📋 SECTION 3: BASIC TROUBLESHOOTING

### **🔍 3.1: COMMON ISSUES & SOLUTIONS**

#### **📋 DIAGNOSTIC COMMANDS:**
```bash
git status                   # Check current state
git remote -v               # Check remote configuration
git log --oneline -5        # Recent commits
```

#### **🚨 COMMON ERRORS & FIXES:**

**Push Issues:**
- **"remote end hung up"** → Repository too large, try smaller commits
- **"Authentication failed"** → Check credentials
- **"Everything up-to-date"** → No new commits to push

**Pull Issues:**
- **"Merge conflicts"** → Resolve conflicts manually, then commit
- **"Your local changes would be overwritten"** → Commit or stash changes first

**General Issues:**
- **"Not a git repository"** → Run `git init` or check directory
- **"Permission denied"** → Check file permissions

### **📊 3.2: REPOSITORY SIZE ISSUES**

#### **📋 QUICK SIZE CHECK:**
```bash
git count-objects -vH        # Repository size
find . -type f -size +10M    # Large files
```

#### **🚨 SIMPLE SIZE GUIDELINES:**
- **< 100MB**: Normal operations
- **> 100MB**: May need cleanup or smaller commits

---

## 🎉 **WORKFLOW SUMMARY - ESSENTIAL GIT OPERATIONS**

### **📋 DAILY GIT WORKFLOW - THEO 0.MD:**
1. **Check status**: `git status`
2. **Create backup**: `git commit -m "BACKUP: Before [task-name]"`
3. **Make changes**: Code modifications
4. **Complete task**: `git commit -m "COMPLETE: [task-name]"`
5. **Push to remote**: `git push origin main`

### **🚨 EMERGENCY PROCEDURES:**
- **Broken code**: `git revert <commit-hash>`
- **Hard rollback**: `git reset --hard <backup-commit-hash>`
- **File restore**: Copy from backup/ folder

### **✅ SUCCESS CRITERIA:**
- **Clean git status** after operations
- **Successful push/pull** without errors
- **Proper commit messages** theo 0.md format
- **Regular backups** created and verified

---

*📝 Essential Git workflow aligned với 0.md approach. Single source of truth cho tất cả git operations.*
