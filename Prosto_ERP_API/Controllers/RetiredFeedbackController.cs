using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace Prosto_ERP_API.Mobile {
    [MobileTransport]
    public sealed class RetiredFeedbackController : ApiController {
        [AcceptVerbs("GET","POST","PUT","PATCH","DELETE")]
        [Route("api/v1/feedback"),Route("api/v1/feedback/{*path}")]
        [Route("api/v1/customer-feedback"),Route("api/v1/customer-feedback/{*path}")]
        [Route("api/v1/customer/feedback/{*path}")]
        public HttpResponseMessage Gone(string path=null) {
            return MobileApiSupport.Error(Request,HttpStatusCode.Gone,"FEEDBACK_MOVED","تتوفر خدمة الشكاوى والاقتراحات الجديدة في بوابتي الموظف والعميل.");
        }
    }
}
