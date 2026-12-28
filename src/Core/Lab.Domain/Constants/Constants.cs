namespace Lab.Domain.Constants
{
    public static class Roles
    {
        // User.Role mein yahi text save hota hai (Web lims.models.ts UserRole ke saath same)
        public const string Owner = "Owner / Admin";
        public const string Receptionist = "Receptionist";
        public const string LabTechnician = "Lab Technician";
        public const string Pathologist = "Pathologist";
        public const string Accountant = "Accountant";
        public const string InventoryManager = "Inventory Manager";

        public static readonly string[] All =
            [Owner, Receptionist, LabTechnician, Pathologist, Accountant, InventoryManager];
    }

    // Onboarding wizard ke business size values (Web auth.service.ts ke saath same)
    public static class BusinessSizes
    {
        public const string Small = "Small";
        public const string Medium = "Medium";
        public const string Large = "Large";

        public static readonly string[] All = [Small, Medium, Large];
    }

    // Onboarding wizard ki industry list (Web auth.service.ts ke saath same)
    public static class Industries
    {
        public static readonly string[] All =
        [
            "Agriculture and Farming", "Automobile", "Chemicals", "Construction and Real Estate",
            "Electronics", "FMCG and Retail", "Food and Beverages", "Healthcare and Pharma",
            "IT and Software Services", "Logistics and Transport", "Textiles and Apparel", "Other"
        ];
    }

    // Authorization policy names — controller par [Authorize(Policy = Policies.AdminOnly)]
    public static class Policies
    {
        public const string AdminOnly = "AdminOnly";
        // Test Management dekhna — web ke sidebar-menu.service.ts wale roles
        public const string TestsView = "TestsView";
        // Test ka naam aur daam chunna — booking form ke liye reception bhi
        public const string TestsLookup = "TestsLookup";
        // Doctors dekhna — wahi menu wale roles; add / edit reception bhi karta hai
        public const string DoctorsView = "DoctorsView";
        public const string DoctorsEdit = "DoctorsEdit";
        // Patients — wahi menu wale roles; add / edit reception bhi karta hai
        public const string PatientsView = "PatientsView";
        public const string PatientsEdit = "PatientsEdit";
        // Packages dekhna — wahi menu wale roles; badalna sirf Owner / Admin
        public const string PackagesView = "PackagesView";
        // Baaki sab bhi web ke menu wale roles
        public const string BookingsView = "BookingsView";
        public const string BookingsEdit = "BookingsEdit";
        public const string BillingEdit = "BillingEdit";
        public const string RefundsEdit = "RefundsEdit";
        public const string Samples = "Samples";
        public const string Laboratory = "Laboratory";
        // Result verify aur report approve
        public const string ResultsVerify = "ResultsVerify";
        public const string ReportsView = "ReportsView";
        public const string Inventory = "Inventory";
        public const string RevenueReports = "RevenueReports";
        public const string InventoryReports = "InventoryReports";
    }

    // JWT token ke andar claim names
    public static class AppClaims
    {
        public const string UserId = "sub";
        public const string Email = "email";
        public const string Name = "name";
        public const string Role = "role";
        public const string CompanyId = "company_id";
    }

    // OtpCode.Purpose values
    public static class OtpPurposes
    {
        public const string Signup = "Signup";
        public const string PasswordReset = "PasswordReset";
    }

    // OTP verify attempts ki limit
    public static class OtpRules
    {
        public const int MaxAttempts = 5;
    }

    // Auth cookie names
    public static class AuthCookies
    {
        public const string Access = "lab_access";
        public const string Refresh = "lab_refresh";
    }

    // Rate limiter policy names
    public static class RateLimitPolicies
    {
        public const string Auth = "auth";
        public const string Refresh = "refresh";
    }

    // Test ka sample — web ke lab-test.service.ts wali list ke saath same
    public static class SampleTypes
    {
        public static readonly string[] All =
        [
            "Whole Blood", "Serum", "Plasma", "Urine", "Stool", "Sputum", "Swab", "Body Fluid", "Tissue", "Other", None
        ];
        // Sample ki zaroorat nahi (jaise ECG)
        public const string None = "No Sample";
    }

    // Reference range kis par lagti hai — web ke reference-range.service.ts ke saath same
    public static class Genders
    {
        public const string All = "All";
        public const string Male = "Male";
        public const string Female = "Female";
        public static readonly string[] Values = [All, Male, Female];

        // Patient ka gender — web ke patient.service.ts ke saath same
        public static readonly string[] OfPatients = [Male, Female, "Other"];
    }

    // Web ke patient.service.ts ke saath same
    public static class BloodGroups
    {
        public static readonly string[] All = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];
    }

    // Umar ki unit — web ke reference-range.service.ts ke saath same
    public static class AgeUnits
    {
        public const string Years = "Years";
        public static readonly string[] Values = ["Days", "Months", Years];

        // Ek unit mein ausat kitne din; 12 months = 1 year
        public static double Days(string unit) => unit switch
        {
            "Days" => 1,
            "Months" => 365.25 / 12,
            _ => 365.25
        };
    }

    // Unique index names — duplicate key error se message map karne ke liye
    public static class DbIndexes
    {
        public const string UserEmail = "IX_tb_users_Email";
        public const string UserMobile = "IX_tb_users_MobileNo";
        public const string CompanyLabin = "IX_tb_companies_Labin";
        public const string TestCategoryCode = "IX_tb_test_categories_CompanyId_Code";
        public const string TestCategoryName = "IX_tb_test_categories_CompanyId_Name";
        public const string LabTestCode = "IX_tb_tests_CompanyId_Code";
        public const string LabTestName = "IX_tb_tests_CompanyId_Name";
        public const string TestParameterName = "IX_tb_test_parameters_TestId_Name";
        public const string ReferenceRangeStart = "IX_tb_reference_ranges_ParameterId_Gender_AgeUnit_AgeFrom";
        public const string DoctorMobileName = "IX_tb_doctors_CompanyId_MobileNo_Name";
        public const string PatientNumber = "IX_tb_patients_CompanyId_Number";
        public const string PatientMobileName = "IX_tb_patients_CompanyId_MobileNo_FirstName_LastName";
        public const string PackageCode = "IX_tb_packages_CompanyId_Code";
        public const string PackageName = "IX_tb_packages_CompanyId_Name";
        public const string BookingNumber = "IX_tb_bookings_CompanyId_Number";
        public const string InventoryCode = "IX_tb_inventory_items_CompanyId_Code";
        public const string SupplierName = "IX_tb_suppliers_CompanyId_Name";
        public const string PurchaseNumber = "IX_tb_purchase_orders_CompanyId_Number";
        public const string ReportTemplateName = "IX_tb_report_templates_CompanyId_Name";
        // Ek user + purpose ka sirf ek unconsumed OTP (parallel resend / login race rokta hai)
        public const string OtpUnconsumed = "IX_tb_otp_codes_UserId_Purpose_Unconsumed";
        // Ek email ka ek hi chalu signup
        public const string PendingSignupOpen = "IX_tb_pending_signups_Email_Open";
    }
}
