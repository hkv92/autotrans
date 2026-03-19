-- Add last_ver column to autotrans_users table
-- This column tracks the app version when user last logged in successfully
-- Format: 'autotrans ver0.1'

-- Add the column if it doesn't exist
ALTER TABLE "public"."autotrans_users"
ADD COLUMN IF NOT EXISTS "last_ver" TEXT DEFAULT NULL;

-- Add comment to describe the column purpose
COMMENT ON COLUMN "public"."autotrans_users"."last_ver" IS 'App version when user last logged in successfully (format: autotrans ver0.1)';

-- Verify the column was added
SELECT column_name, data_type, is_nullable, column_default
FROM information_schema.columns
WHERE table_name = 'autotrans_users' AND column_name = 'last_ver';

-- Show sample of autotrans_users table structure with new column
SELECT id, email, full_name, last_ver, created_at
FROM "public"."autotrans_users"
LIMIT 3;
