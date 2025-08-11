using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FINDOCS.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSchemaWithFileContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Admins",
                columns: table => new
                {
                    EmployeeCode = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    EmployeeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Admin"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admins", x => x.EmployeeCode);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    LogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UserRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ActionDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.LogId);
                });

            migrationBuilder.CreateTable(
                name: "Branches",
                columns: table => new
                {
                    BranchId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BranchDistrict = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BranchLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branches", x => x.BranchId);
                });

            migrationBuilder.CreateTable(
                name: "emp_master",
                columns: table => new
                {
                    EMP_CODE = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    EMP_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EMP_PASS = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EMP_TYPE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GENDER = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MARITAL_STATUS = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PINCODE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FATHER_NAME = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ADDRESS = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    JOIN_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    POST = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GRADE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEPARTMENT = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BRANCH_ID = table.Column<int>(type: "int", nullable: true),
                    BRANCH = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BRANCH_DISTRICT = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AREA_ID = table.Column<int>(type: "int", nullable: true),
                    AREA_NAME = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    REGION = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    STATE_ID = table.Column<int>(type: "int", nullable: true),
                    STATE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    STATUS = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    POS_POC = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LOCALBODY_NAME = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PHONE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QUALIFICATION = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EXPERIENCE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MAILID = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NATIVE_STATE = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RESIGN_ENTER_DT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RELIEVING_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DISCONTINUE_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EMP_ROLE = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emp_master", x => x.EMP_CODE);
                });

            migrationBuilder.CreateTable(
                name: "HRUsers",
                columns: table => new
                {
                    EmployeeCode = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    EmployeeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "HR"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HRUsers", x => x.EmployeeCode);
                });

            migrationBuilder.CreateTable(
                name: "FormSubmissions",
                columns: table => new
                {
                    FormId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    EmployeeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EmployeeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HREmployeeCode = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BranchName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BranchDistrict = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BranchLocation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SubmissionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    HRComment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormSubmissions", x => x.FormId);
                    table.ForeignKey(
                        name: "FK_FormSubmissions_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FormSubmissions_HRUsers_HREmployeeCode",
                        column: x => x.HREmployeeCode,
                        principalTable: "HRUsers",
                        principalColumn: "EmployeeCode",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FormFiles",
                columns: table => new
                {
                    FileId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormId = table.Column<long>(type: "bigint", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormFiles", x => x.FileId);
                    table.ForeignKey(
                        name: "FK_FormFiles_FormSubmissions_FormId",
                        column: x => x.FormId,
                        principalTable: "FormSubmissions",
                        principalColumn: "FormId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Branches_BranchName",
                table: "Branches",
                column: "BranchName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormFiles_FormId",
                table: "FormFiles",
                column: "FormId");

            migrationBuilder.CreateIndex(
                name: "IX_FormSubmissions_BranchId",
                table: "FormSubmissions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_FormSubmissions_HREmployeeCode",
                table: "FormSubmissions",
                column: "HREmployeeCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Admins");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "emp_master");

            migrationBuilder.DropTable(
                name: "FormFiles");

            migrationBuilder.DropTable(
                name: "FormSubmissions");

            migrationBuilder.DropTable(
                name: "Branches");

            migrationBuilder.DropTable(
                name: "HRUsers");
        }
    }
}
