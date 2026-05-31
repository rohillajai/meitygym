using GoIGymMS.Models.Entities;

namespace GoIGymMS.Services.Interfaces
{
    public interface IPdfGenerator
    {
        /// <summary>
        /// Generates a downloadable PDF Gym Pass for the member and returns the file bytes.
        /// </summary>
        byte[] GenerateGymPassPdf(Member member, Membership membership, QrPass qrPass);

        /// <summary>
        /// Generates an attendance report PDF and returns the file bytes.
        /// </summary>
        byte[] GenerateAttendanceReportPdf(IEnumerable<Attendance> attendances, string reportTitle);
    }
}
