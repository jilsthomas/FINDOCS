namespace HRM.Models
{
    public class EmployeeMaster
    {
        public string EMP_CODE { get; set; }
        public string EMP_NAME { get; set; }
        public string EMP_PASS { get; set; }
        public string EMP_TYPE { get; set; }
        public string GENDER { get; set; }
        public string MARITAL_STATUS { get; set; }
        public string PINCODE { get; set; }
        public string FATHER_NAME { get; set; }
        public string ADDRESS { get; set; }
        public DateTime? JOIN_DATE { get; set; }
        public string POST { get; set; }
        public string GRADE { get; set; }
        public string CATEGORY { get; set; }
        public string DEPARTMENT { get; set; }
        public int? BRANCH_ID { get; set; }
        public string BRANCH { get; set; }
        public string BRANCH_DISTRICT { get; set; }
        public int? AREA_ID { get; set; }
        public string AREA_NAME { get; set; }
        public string REGION { get; set; }
        public int? STATE_ID { get; set; }
        public string STATE { get; set; }
        public string STATUS { get; set; }
        public string POS_POC { get; set; }
        public string LOCALBODY_NAME { get; set; }
        public string PHONE { get; set; }
        public string QUALIFICATION { get; set; }
        public string EXPERIENCE { get; set; }
        public string MAILID { get; set; }
        public string NATIVE_STATE { get; set; }
        public DateTime? RESIGN_ENTER_DT { get; set; }
        public DateTime? RELIEVING_DATE { get; set; }
        public DateTime? DISCONTINUE_DATE { get; set; }
        public string EMP_ROLE { get; set; }
    }
}