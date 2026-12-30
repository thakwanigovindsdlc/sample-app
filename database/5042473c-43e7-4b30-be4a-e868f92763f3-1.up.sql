ALTER TABLE "Tasks" ADD COLUMN "Priority" INTEGER NOT NULL DEFAULT 3;
CREATE INDEX "IX_Tasks_Priority" ON "Tasks" ("Priority");
