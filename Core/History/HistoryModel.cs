using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Reflection;
using System.Text;
using Core.Database;
using Core.Utility;
using Microsoft.Data.Sqlite;

namespace Core.History;

public class HistoryModel : IDatabaseAccess<ImageMetadata>
{
    private Dictionary<string, SqlQueryMetadata> Queries { get; } =
        new Dictionary<string, SqlQueryMetadata>
        {
            {
                "SelectAllEncryptionHistory",
                new SqlQueryMetadata(
                    "SelectAllEncryptionHistory",
                    """
                    SELECT * FROM encryption_history
                    ORDER BY created_at DESC
                    """,
                    [new SqliteParameter { }]
                )
            },
            {
                "InsertEncryptionHistory",
                new SqlQueryMetadata(
                    "InsertEncryptionHistory",
                    $"""
                    insert or ignore into encryption_history(
                        image_hash, image_name, path, key, format, width, height, 
                        filedata_blob, filedata_encrypted_blob, has_alpha
                    ) 
                    values(
                        @image_hash, @image_name, @path, @key, @format, @width, @height, 
                        @filedata_blob, @filedata_encrypted_blob, @has_alpha
                    );
                    """,
                    [
                        new SqliteParameter("@image_hash", SqliteType.Text),
                        new SqliteParameter("@image_name", SqliteType.Text),
                        new SqliteParameter("@path", SqliteType.Text),
                        new SqliteParameter("@key", SqliteType.Blob),
                        new SqliteParameter("@format", SqliteType.Text),
                        new SqliteParameter("@width", SqliteType.Integer),
                        new SqliteParameter("@height", SqliteType.Integer),
                        new SqliteParameter("@filedata_blob", SqliteType.Blob),
                        new SqliteParameter("@filedata_encrypted_blob", SqliteType.Blob),
                        new SqliteParameter("@has_alpha", SqliteType.Integer),
                    ]
                )
            },
            {
                "DeleteEncryptionHistory",
                new SqlQueryMetadata(
                    "DeleteEncryptionHistory",
                    """
                        DELETE FROM encryption_history
                        WHERE image_hash = @image_hash
                    """,
                    [new SqliteParameter("@image_hash", SqliteType.Text)]
                )
            },
        };

    public List<ImageMetadata> ExecuteSelect(string sqlKey)
    {
        using var connection = new SqliteConnection(AppRepository.ConnString);
        connection.Open();
        SqlQueryMetadata queryMetadata = Queries[sqlKey];
        var command = connection.CreateCommand();
        command.CommandText = queryMetadata.Sql;
        using var reader = command.ExecuteReader();
        List<ImageMetadata> imageMetadataBuffer = new();
        while (reader.Read())
        {
            ImageMetadata imageMetadata = new ImageMetadata.ImageMetadataBuilder()
                .WithImageHash(reader["image_hash"].ToString())
                .WithFilename(reader["image_name"].ToString())
                .WithPath(reader["path"].ToString())
                .WithKey(
                    new DecryptionKey(Converters.FromByteArrayToDoubleArray((byte[])reader["key"]))
                )
                .WithImageFormat(reader["format"].ToString())
                .WithDimensions(
                    new(Convert.ToUInt32(reader["width"]), Convert.ToUInt32(reader["height"]))
                )
                .WithFiledataBlob((byte[])reader["filedata_blob"])
                .WithFiledataEncryptedBlob((byte[])reader["filedata_encrypted_blob"])
                .WithHasAlpha(Convert.ToBoolean(reader["has_alpha"]))
                .Build();
            imageMetadata.ImageHash = reader["image_hash"].ToString();
            imageMetadataBuffer.Add(imageMetadata);
        }
        return imageMetadataBuffer;
    }

    public ImageMetadata ExecuteInsert(string sqlKey, ImageMetadata imageMetadata)
    {
        using var connection = new SqliteConnection(AppRepository.ConnString);
        connection.Open();

        SqlQueryMetadata queryMetadata = Queries[sqlKey];
        using var command = connection.CreateCommand();
        command.CommandText = queryMetadata.Sql;
        foreach (SqliteParameter param in queryMetadata.Parameters)
        {
            param.Value = param.ParameterName switch
            {
                "@image_hash" => (object)imageMetadata.ImageHash ?? DBNull.Value,
                "@image_name" => (object)imageMetadata.Filename ?? DBNull.Value,
                "@path" => imageMetadata.Path ?? string.Empty,
                "@key" => (object)(Converters.FromDoubleArrayToByteArray(imageMetadata.Key?.Value))
                    ?? DBNull.Value,
                "@format" => (object)imageMetadata.ImageFormat?.ToString() ?? DBNull.Value,
                "@width" => (object)imageMetadata.Dimensions?.Width ?? DBNull.Value,
                "@height" => (object)imageMetadata.Dimensions?.Height ?? DBNull.Value,
                "@filedata_blob" => (object)imageMetadata.FiledataBlob ?? DBNull.Value,
                "@filedata_encrypted_blob" => (object)imageMetadata.FiledataEncryptedBlob
                    ?? DBNull.Value,
                "@has_alpha" => imageMetadata.HasAlpha ? 1 : 0,
                "@entropy" => imageMetadata.Entropy,
                _ => DBNull.Value,
            };
            command.Parameters.Add(param);
        }
        command.ExecuteNonQuery();
        return imageMetadata;
    }

    public bool ExecuteDelete(string sqlKey, string key)
    {
        using var connection = new SqliteConnection(AppRepository.ConnString);
        connection.Open();

        SqlQueryMetadata queryMetadata = Queries[sqlKey];
        using var command = connection.CreateCommand();
        command.CommandText = queryMetadata.Sql;
        command.Parameters.Add(
            new SqliteParameter("@image_hash", SqliteType.Text)
            {
                Value = (object?)key ?? DBNull.Value,
            }
        );

        return command.ExecuteNonQuery() > 0;
    }

    public void ExecuteDeleteAll()
    {
        using var connection = new SqliteConnection(AppRepository.ConnString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM encryption_history";
        command.ExecuteNonQuery();
    }
}
