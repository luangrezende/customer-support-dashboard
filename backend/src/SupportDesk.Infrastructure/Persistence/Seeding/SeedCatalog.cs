using SupportDesk.Domain.Enums;
using static SupportDesk.Domain.Enums.TicketCategory;
using static SupportDesk.Domain.Enums.TicketPriority;
using static SupportDesk.Domain.Enums.TicketStatus;

namespace SupportDesk.Infrastructure.Persistence.Seeding;

internal static class SeedCatalog
{
    private const string Ana = "Ana Souza";
    private const string Ben = "Ben Carter";
    private const string Chloe = "Chloe Martin";
    private const string Diego = "Diego Ramos";
    private const string Emma = "Emma Wilson";

    public static IReadOnlyList<SeedCustomer> Customers { get; } =
    [
        new("Priya Nair", "priya.nair@example.com"),
        new("Marcus Webb", "marcus.webb@example.org"),
        new("Sofia Almeida", "sofia.almeida@example.com"),
        new("Jonas Keller", "jonas.keller@example.org"),
        new("Hannah Brooks", "hannah.brooks@example.com"),
        new("Tomas Rivera", "tomas.rivera@example.com"),
        new("Aisha Rahman", "aisha.rahman@example.org"),
        new("Liam O'Connor", "liam.oconnor@example.com"),
        new("Mei Tanaka", "mei.tanaka@example.org"),
        new("Oliver Grant", "oliver.grant@example.com"),
        new(null, "fatima.zahra@example.org"),
        new("Daniel Costa", null),
        new("Grace Nguyen", "grace.nguyen@example.com"),
        new("Henrik Larsen", "henrik.larsen@example.org"),
    ];

    public static IReadOnlyList<SeedScenario> Scenarios { get; } =
    [
        new(0, "Invoice shows wrong VAT rate for November", "Our November invoice (INV-20418) applies 20% VAT, but we are a registered EU business and should be on reverse charge. Could you re-issue it? Our finance team closes the books on Friday.", Billing, Medium, 2.5, Open, null),
        new(1, "Cannot log in after password reset", "I reset my password twice this morning and the reset email arrives, but signing in afterwards still says 'invalid credentials'. Other people on my team are fine. This is blocking me from the weekly reports.", Account, High, 6.8, InProgress, Ben),
        new(2, "Report export to CSV times out", "Exporting more than about 20k rows from the Reports page spins for a minute and then shows 'Request timed out'. Smaller exports work fine. It started after last week's release.", Technical, High, 30, InProgress, Chloe),
        new(3, "Dark mode for the web app", "Several of our agents work night shifts and the bright interface is tiring. It would be great to have a dark theme, or at least one that follows the system setting.", FeatureRequest, Low, 90, Open, null),
        new(4, "Charged twice for the Team plan", "We were charged twice for our Team plan on the 1st (two identical card payments of $480). Please refund the duplicate payment as soon as possible.", Billing, High, 4, Open, null),
        new(5, "SSO sign-in loops back to the login page", "Since this morning our Okta users get redirected back to the sign-in page after authenticating. Password login still works. We have not changed anything on our identity provider.", Account, High, 1.2, InProgress, Ana),
        new(6, "How do I add seats mid-cycle?", "We just hired three people and need more seats. Will we be billed pro rata for the rest of the month? I could not find this in the help center.", Billing, Low, 20, Resolved, Diego),
        new(7, "Webhook deliveries failing with 502", "Since yesterday evening about half of our webhook deliveries fail with a 502 from your gateway. Our endpoint logs show nothing arriving, so it looks like it happens on your side. Orders are not syncing.", Technical, High, 26, InProgress, Emma),
        new(8, "Update billing contact email", "Please change the billing contact to our new finance mailbox, finance@example.org. Invoices keep going to a colleague who has left the company.", Account, Low, 140, Closed, Ben),
        new(9, "Mobile app crashes when opening attachments", "On the Android app (v3.8.2) tapping any PDF attachment closes the app immediately. iOS works. I tried reinstalling and it still happens on a Pixel 8.", Technical, Medium, 52, InProgress, Chloe),
        new(10, "Add Slack notifications for new tickets", "It would be very helpful to post a message in a Slack channel when a ticket is assigned to our team. Right now we rely on email, which gets buried.", FeatureRequest, Low, 200, Closed, Ana),
        new(11, "Refund request for unused annual licences", "We cancelled two of our ten annual licences in the first week after renewal, as agreed with your sales team. Can you confirm the refund amount and when it will reach us?", Billing, Medium, 75, Resolved, Diego),
        new(12, "Two-factor codes are not accepted", "My authenticator codes are rejected on every attempt since I changed phones. I still have the old phone, but I cannot get past the verification step. It is urgent, I need to approve invoices today.", Account, High, 3.1, Open, null),
        new(0, "Search returns no results for archived tickets", "Searching for a customer name only returns open tickets. Archived ones used to appear when we ticked 'include archived', but the checkbox is gone.", Technical, Medium, 120, Closed, Chloe),
        new(1, "API rate limit lower than documented", "The docs say 600 requests per minute for the Business plan, but we start getting 429 responses at about 300. We have been on Business since March. Can you check our limits?", Technical, Medium, 19, InProgress, Emma),
        new(2, "Please add bulk import for contacts", "We have around 3,000 contacts in a spreadsheet and adding them one by one is not realistic. A CSV import would be great.", FeatureRequest, Medium, 160, Open, Ben),
        new(3, "Receipt needed for expense report", "Could you send me a PDF receipt for the October payment? The invoice in the portal only shows the amount, and our expense tool requires the billing address too.", Billing, Low, 8, Resolved, Diego),
        new(4, "Cannot invite new team members", "When I click 'Invite member' nothing happens and the browser console shows a 403. I am the workspace owner and it worked last month.", Account, Medium, 11, Open, Ana),
        new(5, "Dashboard charts are blank on Safari", "The charts on the main dashboard show empty frames in Safari 17 on macOS. Chrome and Firefox are fine. Tables load as expected.", Technical, Medium, 45, Resolved, Chloe),
        new(6, "Outage: the whole workspace is down!!", "Nobody on our team can open the workspace, we just get a white page and then a 503. This is unacceptable, we have customers waiting and it is the third time this month!!", Technical, High, 0.8, Open, null),
        new(7, "Question about data retention", "How long do you keep deleted tickets and attachments? Our security review asks for the exact retention period and whether we can shorten it.", General, Low, 66, InProgress, Emma),
        new(8, "Change plan from monthly to annual", "We would like to switch to annual billing to get the discount mentioned on your pricing page. What happens with the current month?", Billing, Low, 30, Resolved, Diego),
        new(9, "Typo in the German reminder emails", "The reminder email says 'Ihr Ticket wurde gelöst' even when the ticket is still open. It looks like the wrong template is used for reminders.", Technical, Low, 280, Closed, Ben),
        new(10, "Agent status stuck on Away", "Some of our agents remain 'Away' after they come back, and new tickets are not routed to them. Refreshing does not help, they have to log out and in.", Technical, Medium, 5, InProgress, Chloe),
        new(11, "Need a quote for 50 additional seats", "We are growing and expect to add about 50 seats next quarter. Can someone send a quote and tell us about volume discounts?", General, Low, 14, Open, null),
        new(12, "Account locked after too many attempts", "My account got locked after I mistyped the password a few times. The unlock email never arrived and I checked spam. I need access to answer customers.", Account, High, 7.3, Open, Ana),
        new(13, "Export of the audit log", "For our SOC 2 audit we need an export of the audit log for the last 90 days, including who changed which setting. Is that available?", FeatureRequest, Medium, 95, InProgress, Emma),
        new(13, "Invoice PDF is missing the PO number", "We need our purchase order number printed on every invoice. I added it in the billing settings last week, but the PDF generated today does not show it.", Billing, Medium, 22, Open, Diego),
        new(0, "Ticket attachments over 10 MB fail to upload", "Uploading a 14 MB screen recording fails with 'Upload error' after reaching about 80%. Smaller files are fine. Is there a size limit we should know about?", Technical, Low, 70, Open, Chloe),
        new(1, "Remove a former employee from the workspace", "Marcus left our company last Friday. Please remove his access and transfer his open tickets to the support queue.", Account, Medium, 36, Resolved, Ana),
        new(2, "Custom fields on the ticket form", "We would like to add our own fields (order number, region) to the ticket form and filter by them. Is this on the roadmap?", FeatureRequest, Medium, 220, Open, null),
        new(3, "Payment failed but the card is valid", "The renewal payment failed three times with 'card declined', but the same card works everywhere else and our bank confirms no block. Our subscription expires tomorrow.", Billing, High, 5.5, InProgress, Diego),
        new(4, "Emails from the helpdesk land in spam", "Replies sent from your helpdesk to our customers at a few providers end up in spam. Could you check SPF and DKIM for our custom domain?", Technical, Medium, 60, InProgress, Emma),
        new(5, "Wrong timezone in the weekly report", "The weekly summary email shows the numbers for Monday to Sunday in UTC, but our week starts on Sunday evening in Sydney. Can the timezone be configured?", FeatureRequest, Low, 130, Open, null),
        new(6, "Cannot see tickets from another team", "After the permissions update I no longer see tickets assigned to the Billing team, although I am an admin. My colleague sees them.", Account, Medium, 9, InProgress, Ben),
        new(7, "Saved filters disappeared", "All saved filters on my ticket view are gone since this morning. I rely on them every day to prioritise the queue.", Technical, Medium, 3.6, Open, null),
        new(8, "Invoice in the wrong currency", "We are billed in USD but our contract says EUR. The last two invoices are in dollars. Please correct this and re-issue them.", Billing, Medium, 48, Resolved, Diego),
        new(9, "Is there an on-premise version?", "Our compliance team asks whether the product can be hosted on our own infrastructure. If not, in which regions is data stored?", General, Low, 180, Closed, Ana),
        new(10, "Chat widget overlaps the cookie banner", "On mobile our visitors cannot accept the cookie banner because the chat widget sits on top of the button. Can the widget position be adjusted?", Technical, Low, 40, Resolved, Chloe),
        new(11, "Reset two-factor for a colleague", "Our colleague lost her phone and cannot sign in. As the account admin I would like to reset her two-factor setup so she can enrol the new device.", Account, High, 2.2, Open, Ben),
        new(12, "Reports show zero resolved tickets", "The Resolved tickets metric in Reports has shown 0 since Monday, even though we closed dozens. The ticket list itself looks right.", Technical, Medium, 55, InProgress, Emma),
        new(13, "Allow macros in the reply editor", "Our agents type the same answers all day. Saved replies or macros with placeholders such as the customer name would save a lot of time.", FeatureRequest, Medium, 250, Closed, Ana),
        new(0, "Cancel auto-renewal", "Please turn off auto-renewal for our account before the 15th. We will decide next month whether to continue.", Billing, Low, 100, Closed, Diego),
        new(1, "Login page shows a certificate warning", "Several colleagues report a certificate warning when opening our custom support domain. It started this morning.", Technical, High, 12, InProgress, Chloe),
        new(2, "Unexpected charge for extra storage", "There is a $39 'Extra storage' line on our invoice but we never added storage. Can you explain what it is for?", Billing, Medium, 28, Open, Diego),
        new(3, "Mentions do not notify the mentioned agent", "When I @mention a colleague in an internal note they get no notification, neither in the app nor by email.", Technical, Medium, 15, Open, null),
        new(4, "Merge duplicate customer profiles", "We have the same customer twice with different spellings of her name. Can you merge the profiles and keep the history?", General, Low, 85, Resolved, Ana),
        new(5, "Slow loading of the ticket list", "The ticket list takes 8 to 10 seconds to load in the mornings, mostly when it shows the filters. It was instant a couple of weeks ago.", Technical, Medium, 170, Closed, Emma),
        new(6, "Add a customer satisfaction survey", "After a ticket is resolved we would like to send a short satisfaction survey automatically and see the scores in Reports.", FeatureRequest, Medium, 300, Open, null),
        new(7, "Cannot change my email address", "I changed jobs and need to update the email on my account. The field is greyed out in my profile settings.", Account, Low, 25, Resolved, Ben),
        new(8, "Subscription shows expired but we paid", "The banner says our subscription expired yesterday, but the payment went out on time and I have the bank confirmation. Several features are locked.", Billing, High, 9.5, InProgress, Diego),
        new(9, "Webhook signature does not validate", "We verify the signature header with the secret from the settings page, but every payload fails validation since we rotated the secret.", Technical, Medium, 33, InProgress, Emma),
        new(10, "Translate the customer portal to Portuguese", "Our customers are mostly in Brazil and the portal is only available in English. Are other languages planned?", FeatureRequest, Low, 310, Open, null),
        new(11, "Where can I find the API key?", "I cannot find the API key in the settings. The documentation mentions a Developer section that I do not see.", General, Low, 6, Resolved, Ana),
        new(12, "Agents see tickets twice in the queue", "Since the update some tickets appear twice in the shared queue. Opening one shows the same ticket number.", Technical, Medium, 1.8, Open, null),
        new(13, "Request for a data processing agreement", "Please send us your standard data processing agreement so our legal team can countersign it before the end of the month.", General, Medium, 70, Open, Emma),
        new(0, "Password reset email never arrives", "I requested a password reset five times and nothing arrives. I checked spam and our IT confirmed that your domain is not blocked.", Account, High, 17, Resolved, Ben),
        new(1, "Refund for a cancelled add-on", "We removed the Advanced Analytics add-on on the 3rd, but were charged for the whole month. Please refund the difference.", Billing, Low, 110, Resolved, Diego),
        new(2, "Keyboard shortcuts for the ticket view", "It would be great to navigate the ticket list with the keyboard, for example j and k to move and Enter to open a ticket.", FeatureRequest, Low, 330, Closed, Ana),
        new(3, "Attachments missing from forwarded emails", "When a customer forwards an email with images to the support address, the ticket shows the text but none of the attachments.", Technical, High, 20, Open, Chloe),
        new(4, "Admin cannot change the workspace name", "I am an admin, but the workspace name field is read-only in the settings. We rebranded last month and need to update it.", Account, Low, 50, Open, null),
        new(5, "Billing portal shows an old payment method", "We replaced our corporate card but the billing portal still lists the old one as default and I cannot remove it.", Billing, Medium, 10, InProgress, Diego),
        new(6, "Auto-assignment ignores working hours", "Tickets that arrive at night are assigned to agents who are off shift. Can routing respect the working hours we configured?", FeatureRequest, Medium, 150, Open, Ben),
    ];

    public static IReadOnlyDictionary<TicketCategory, string[]> AgentReplies { get; } =
        new Dictionary<TicketCategory, string[]>
        {
            [Billing] =
            [
                "I have checked the invoice history and can see the charge you mention. I am raising it with our billing team now.",
                "The correction has been submitted. You will receive an updated invoice within one business day.",
                "Thanks for the details. I have applied the change to your account, please tell me if the next invoice still looks off.",
            ],
            [Technical] =
            [
                "Thanks for the report. I can reproduce this on our side and have shared it with the engineering team.",
                "Engineering found the cause and a fix is being tested. I will update you as soon as it is deployed.",
                "Could you send the approximate time it happened and your workspace URL? That helps us find it in the logs.",
            ],
            [Account] =
            [
                "I have verified your identity and checked the account. Could you try again and tell me what you see?",
                "I have reset the affected session on our side. If it still fails, please sign in from a private window.",
                "The permission has been updated for your user. Please refresh the page and confirm it works.",
            ],
            [FeatureRequest] =
            [
                "Thank you for the suggestion. I have logged it with the product team along with your use case.",
                "This is on our radar. I cannot promise a date, but I will let you know when there is news.",
                "Good idea. A few other customers asked for the same thing, so I added your vote to the request.",
            ],
            [General] =
            [
                "Thanks for getting in touch. I have forwarded your question to the right person and will come back to you shortly.",
                "Here is the information you asked for. Let me know if you need anything else.",
                "I have sent you a follow-up email with the details we discussed.",
            ],
        };

    public static IReadOnlyList<string> CustomerReplies { get; } =
    [
        "Thank you, that helps. Let me know if you need anything else from me.",
        "Any update on this? We are still seeing the same behaviour.",
        "Confirmed, it works for me now. Thanks for the quick help!",
        "I attached a screenshot to the email thread, did you receive it?",
        "That makes sense. Please keep me posted.",
    ];
}
