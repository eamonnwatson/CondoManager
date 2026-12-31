using CondoScope.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CondoScope.Persistence.Configurations;

public class RecurringFeeConfiguration : IEntityTypeConfiguration<RecurringFee>
{
    public void Configure(EntityTypeBuilder<RecurringFee> builder)
    {
        builder.HasKey(rf => rf.Id);

        builder.Property(rf => rf.Id)
            .HasConversion(
                id => id.ToString(),
                id => Ulid.Parse(id));

        builder.Property(rf => rf.UnitId)
            .HasConversion(new ValueConverter<Ulid, string>(
                id => id.ToString(),
                id => Ulid.Parse(id)));

        builder.Property(rf => rf.Description)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(rf => rf.Category)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(rf => rf.Frequency)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(rf => rf.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        // Never SetNull: a null UnitId means every unit, so one owner's fee would become everyone's.
        builder.HasOne(rf => rf.Unit)
            .WithMany()
            .HasForeignKey(rf => rf.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
