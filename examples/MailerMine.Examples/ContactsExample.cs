namespace MailerMine.Examples;

/// <summary>Upserts a contact, tags it, adds it to a list and pages through contacts.</summary>
public static class ContactsExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var contact = await client.Contacts.UpsertAsync(new CreateContactRequest
        {
            Email = "ada@example.com",
            FirstName = "Ada",
            LastName = "Lovelace",
            TagNames = ["beta"],
        });
        output.WriteLine($"Contact {contact.Data.Id} <{contact.Data.Email}>");

        var list = await client.Lists.CreateAsync(new CreateListRequest { Name = "Newsletter" });
        await client.Lists.AddContactAsync(list.Data.Id, contact.Data.Id);

        var page = 1;
        while (true)
        {
            var contacts = await client.Contacts.ListAsync(new ListContactsParams { Page = page, PerPage = 100, Status = "active" });
            foreach (var c in contacts)
            {
                output.WriteLine($"- {c.Email}");
            }
            if (!contacts.Pagination.HasNextPage)
            {
                break;
            }
            page++;
        }
    }
}
